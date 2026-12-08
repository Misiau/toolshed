using System.ComponentModel;
using System.Reflection;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using ToolShed.Mcp;
using ToolShed.Mcp.Tools;
using ToolShed.Rag;

namespace ToolShed.Mcp.Tests;

/// <summary>Narzędzia to zwykłe metody: testujemy je bez harnessu, bez modelu i bez sieci.</summary>
public class CatalogToolsTests
{
    private static readonly IItemRepository Items = new InMemoryItemRepository(SampleData.Items);
    private static readonly ICustomerRepository Customers = new InMemoryCustomerRepository(SampleData.Customers);

    [Fact]
    public void List_items_marks_item_in_repair_as_not_rentable()
    {
        var items = CatalogTools.ListItems(Items);

        Assert.Equal(8, items.Count);
        Assert.False(items.Single(i => i.Id == 7).Rentable);
    }

    [Fact]
    public void Quote_for_weekdays_uses_pricing_service_and_deposit()
    {
        // wtorek-czwartek, Piotr (bez klubu), wiertarka 25 zł/dzień
        var q = CatalogTools.GetQuote(Items, Customers, new PricingService(), 1, 2, "2026-12-15", "2026-12-17");

        Assert.Equal(3, q.Days);
        Assert.Equal(75m, q.Total);
        Assert.Equal(100m, q.Deposit);
    }

    [Fact]
    public void Quote_with_bad_date_returns_readable_error_for_the_model()
    {
        var ex = Assert.Throws<McpException>(() =>
            CatalogTools.GetQuote(Items, Customers, new PricingService(), 1, 2, "15.12.2026", "2026-12-17"));

        Assert.Contains("RRRR-MM-DD", ex.Message);
    }
}

public class KnowledgeSearchTests
{
    [Fact]
    public void Keyword_search_finds_mower_manual_without_api_key()
    {
        var root = RagOptions.FindRepoRoot(AppContext.BaseDirectory)!;
        var search = new KnowledgeSearch(new RagOptions { RepoRoot = root });

        var hits = search.KeywordSearch("jaki olej do kosiarki", 3);

        Assert.Contains("sprzet/kosiarka-spalinowa.md", hits[0].Source);
    }
}

public class ToolContractTests
{
    /// <summary>Model widzi tylko nazwę, opis i parametry. Narzędzie bez opisu to narzędzie, którego model nie użyje dobrze.</summary>
    [Fact]
    public void Every_tool_and_parameter_has_a_description()
    {
        var tools = typeof(CatalogTools).Assembly.GetTypes()
            .Where(t => t.GetCustomAttribute<McpServerToolTypeAttribute>() is not null)
            .SelectMany(t => t.GetMethods())
            .Where(m => m.GetCustomAttribute<McpServerToolAttribute>() is not null)
            .ToList();

        Assert.True(tools.Count >= 4);
        foreach (var m in tools.Where(m => m.Name != nameof(ComplaintTools.CountComplaints)))
        {
            Assert.False(string.IsNullOrWhiteSpace(m.GetCustomAttribute<DescriptionAttribute>()?.Description), m.Name);
            foreach (var p in m.GetParameters().Where(p => p.ParameterType.IsPrimitive || p.ParameterType == typeof(string)))
                Assert.NotNull(p.GetCustomAttribute<DescriptionAttribute>());
        }
    }
}
