using ToolShed;

namespace ToolShed.Tests;

public class LongTermPricingTests
{
    private readonly PricingService _pricing = new();

    [Fact]
    public void Quote_LongTermLoan_SevenDays_WeekendDaysCounted()
    {
        // Poniedziałek 2 marca do niedzieli 8 marca (RENT-12: oba końce się liczą).
        // Okres zawiera sobotę 7 marca i niedzielę 8 marca — oba są dniami weekendowymi (RENT-30),
        // także niedzielę jako dzień zwrotu.
        var quote = _pricing.Quote(TestData.Drill(dailyRate: 10m), TestData.Standard(), TestData.Monday, TestData.Monday.AddDays(6));

        Assert.Equal(7, quote.Days);
        Assert.Equal(2, quote.WeekendDays);
        // base = 7 * 10 = 70
        // weekendDiscount = 2 * 10 * 0.3 = 6
        // afterWeekend = 64
        // longTermDiscount = 64 * 0.15 = 9.60
        // total = 64 - 9.60 = 54.40
        Assert.Equal(9.60m, quote.LongTermDiscount);
        Assert.Equal(54.40m, quote.Total);
    }
}
