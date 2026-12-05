using ToolShed;

namespace ToolShed.Tests;

/// <summary>
/// Zgłoszenie klientki (członkini klubu): namiot od soboty do niedzieli, zawyżona kwota.
/// RENT-12: okres liczy się włącznie z dniem odbioru i dniem zwrotu;
/// RENT-30: dni weekendowe 30% tańsze, także gdy jest to dzień odbioru albo zwrotu;
/// RENT-31: członkowie klubu dostają dodatkowe 10% od kwoty po rabacie weekendowym.
/// </summary>
public class WeekendReturnDayTests
{
    private readonly PricingService _pricing = new();

    [Fact]
    public void Quote_SaturdayToSunday_Member_BothDaysWeekend()
    {
        // sobota 7 marca -> niedziela 8 marca 2026, stawka 18 zł (jak namiot w SampleData)
        var saturday = TestData.Monday.AddDays(5);
        var sunday = TestData.Monday.AddDays(6);
        var quote = _pricing.Quote(TestData.Drill(dailyRate: 18m), TestData.Member(), saturday, sunday);

        Assert.Equal(2, quote.Days);
        Assert.Equal(2, quote.WeekendDays); // RENT-30: niedzielę (dzień zwrotu) też liczymy
        Assert.Equal(36m, quote.BasePrice);
        Assert.Equal(10.80m, quote.WeekendDiscount);
        Assert.Equal(2.52m, quote.MemberDiscount);
        Assert.Equal(22.68m, quote.Total);
    }

    [Fact]
    public void Quote_SaturdayToSunday_NonMember_BothDaysWeekend()
    {
        // ten sam okres bez rabatu członkowskiego: sam rabat weekendowy
        var saturday = TestData.Monday.AddDays(5);
        var sunday = TestData.Monday.AddDays(6);
        var quote = _pricing.Quote(TestData.Drill(dailyRate: 18m), TestData.Standard(), saturday, sunday);

        Assert.Equal(2, quote.WeekendDays);
        Assert.Equal(10.80m, quote.WeekendDiscount);
        Assert.Equal(25.20m, quote.Total);
    }
}