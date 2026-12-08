using Microsoft.SemanticKernel.Connectors.InMemory;

namespace ToolShed.Rag.Tests;

/// <summary>Narzędzie policz_cene na prawdziwym cenniku 2026; „dziś” = wtorek 2026-12-08.</summary>
public class PriceToolTests
{
    private static readonly DateOnly Today = new(2026, 12, 8);

    private static PriceTool Tool() =>
        new(new RagOptions { RepoRoot = RagOptions.FindRepoRoot(AppContext.BaseDirectory)!, Today = Today });

    [Fact]
    public void Uses_only_the_current_price_list()
    {
        var mower = Tool().Find("Kosiarka spalinowa")!;

        Assert.Equal(60m, mower.DailyRate); // cennik 2026; archiwalny 2024 podaje 50 zł
        Assert.Equal(200m, mower.MinimumDeposit);
        Assert.EndsWith("cennik-2026.md", mower.Source);
        Assert.DoesNotContain(Tool().LoadPriceList(), i => i.Source.EndsWith("cennik-2024.md"));
    }

    [Theory]
    [InlineData("kosiarkę")]
    [InlineData("KOSIARKA")]
    [InlineData("kosiarki spalinowej")]
    public void Finds_equipment_in_other_word_forms(string name) =>
        Assert.Equal("Kosiarka spalinowa", Tool().Find(name)?.Equipment);

    [Fact]
    public void Saturday_to_sunday_for_a_member_is_two_weekend_days()
    {
        var tool = Tool();

        // RENT-12: sobota i niedziela to 2 dni; RENT-30: oba weekendowe; RENT-31: −10% po rabacie weekendowym.
        var q = tool.Calculate(tool.Find("kosiarka")!, new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 13), member: true);

        Assert.Equal(2, q.Days);
        Assert.Equal(2, q.WeekendDays);
        Assert.Equal(120m, q.BasePrice);
        Assert.Equal(36m, q.WeekendDiscount);
        Assert.Equal(8.40m, q.MemberDiscount);
        Assert.Equal(75.60m, q.Total);
        Assert.Equal(0m, q.Deposit);
    }

    [Fact]
    public void Weekend_day_counts_also_when_it_is_the_return_day()
    {
        var tool = Tool();

        // Piątek–sobota: sobota to dzień zwrotu i też jest tańsza (RENT-30).
        var q = tool.Calculate(tool.Find("wiertarka")!, new DateOnly(2026, 12, 11), new DateOnly(2026, 12, 12), member: false);

        Assert.Equal(1, q.WeekendDays);
        Assert.Equal(25m + 25m * 0.7m, q.Total);
        Assert.Equal(100m, q.Deposit);
    }

    [Fact]
    public void Minimum_charge_applies_to_cheap_short_rentals()
    {
        var tool = Tool();

        var q = tool.Calculate(tool.Find("drabina")!, new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 12), member: true);

        Assert.Equal(15m, q.Total); // 15 × 0,7 × 0,9 = 9,45 → minimum 15 zł (RENT-32)
    }

    [Fact]
    public void Rejects_periods_against_rent_13()
    {
        var tool = Tool();
        var mower = tool.Find("kosiarka")!;

        Assert.Throws<ArgumentException>(() => tool.Calculate(mower, new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 9), false));
        Assert.Equal(30, tool.Calculate(mower, new DateOnly(2026, 12, 10), new DateOnly(2027, 1, 8), false).Days);
        Assert.Throws<ArgumentException>(() => tool.Calculate(mower, new DateOnly(2026, 12, 10), new DateOnly(2027, 1, 9), false));
    }

    [Fact]
    public void Text_for_the_model_has_the_breakdown_and_handles_errors()
    {
        var tool = Tool();

        var ok = tool.Price("kosiarkę", "2026-12-12", "2026-12-13", czlonekKlubu: true);
        Assert.Contains("2 dni", ok);
        Assert.Contains("Do zapłaty: 75,60 zł", ok);
        Assert.Contains("cennik-2026.md", ok);

        Assert.Contains("Dostępny sprzęt:", tool.Price("koparka", "2026-12-12", "2026-12-13"));
        Assert.Contains("RRRR-MM-DD", tool.Price("kosiarka", "12.12.2026", "13.12.2026"));
        Assert.Contains("przeszłości", tool.Price("kosiarka", "2026-12-01", "2026-12-02"));
    }

    [Fact]
    public void Is_exposed_to_the_model_and_mentioned_in_the_prompt()
    {
        var root = RagOptions.FindRepoRoot(AppContext.BaseDirectory)!;
        var options = new RagOptions { RepoRoot = root, Today = Today };
        var rag = new RagService(new FakeEmbeddingGenerator(), new FakeChatClient(),
            new InMemoryVectorStore().GetCollection<string, KnowledgeChunk>("t"), options, prices: new PriceTool(options));

        var fn = Tool().AsAIFunction();

        Assert.Equal(PriceTool.Name, fn.Name);
        Assert.Contains("odbior", fn.JsonSchema.ToString());
        Assert.Contains(PriceTool.Name, rag.BuildSystemPrompt());
    }
}
