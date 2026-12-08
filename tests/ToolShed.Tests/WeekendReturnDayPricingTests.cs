using ToolShed;

namespace ToolShed.Tests;

/// <summary>
/// Zgłoszenie #7: członkini klubu, namiot od soboty do niedzieli, "zapłaciła za dużo".
/// RENT-30: dni weekendowe są 30% tańsze, także gdy jest to dzień odbioru albo zwrotu.
/// </summary>
public class WeekendReturnDayPricingTests
{
    private readonly PricingService _pricing = new();

    private static readonly DateOnly Saturday = TestData.Monday.AddDays(5);

    private static Item Tent() => new()
    {
        Id = 8,
        Name = "Namiot 4-osobowy",
        Category = ItemCategory.Camping,
        DailyRate = 18m,
        ReplacementValue = 500m,
        MinimumDeposit = 50m,
    };

    [Fact]
    public void Quote_SaturdayToSunday_ReturnDayCountsAsWeekendDay()
    {
        var quote = _pricing.Quote(Tent(), TestData.Standard(), Saturday, Saturday.AddDays(1));

        Assert.Equal(2, quote.Days);
        Assert.Equal(2, quote.WeekendDays);
        Assert.Equal(10.80m, quote.WeekendDiscount);
        Assert.Equal(25.20m, quote.Total);
    }

    [Fact]
    public void Quote_MemberSaturdayToSunday_PaysBothWeekendDaysDiscounted()
    {
        // 2 × 18 = 36; −30% za 2 dni weekendowe = 25,20; −10% członkowskie = 22,68
        var quote = _pricing.Quote(Tent(), TestData.Member(), Saturday, Saturday.AddDays(1));

        Assert.Equal(2.52m, quote.MemberDiscount);
        Assert.Equal(22.68m, quote.Total);
    }

    [Fact]
    public void Quote_FridayToSaturday_ReturnDaySaturdayDiscounted()
    {
        // piątek pełna cena 18, sobota (dzień zwrotu) 18 − 5,40 = 12,60 → 30,60
        var quote = _pricing.Quote(Tent(), TestData.Standard(), Saturday.AddDays(-1), Saturday);

        Assert.Equal(1, quote.WeekendDays);
        Assert.Equal(30.60m, quote.Total);
    }
}
