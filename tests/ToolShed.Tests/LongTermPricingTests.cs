using ToolShed;

namespace ToolShed.Tests;

public class LongTermPricingTests
{
    private readonly PricingService _pricing = new();

    [Fact]
    public void Quote_LongTermLoan_WeekdaysOnly_SevenDays()
    {
        // Poniedziałek 2 marca do niedzieli 8 marca:
        // day = from; day < to (czyli 2 do 7 włącznie): 2, 3, 4, 5, 6, 7. 
        // 7 marca to sobota, więc jest 1 dzień weekendowy w pętli.
        var quote = _pricing.Quote(TestData.Drill(dailyRate: 10m), TestData.Standard(), TestData.Monday, TestData.Monday.AddDays(6));

        Assert.Equal(7, quote.Days);
        Assert.Equal(1, quote.WeekendDays); 
        // base = 7 * 10 = 70
        // weekendDiscount = 1 * 10 * 0.3 = 3
        // afterWeekend = 67
        // longTermDiscount = 67 * 0.15 = 10.05
        // total = 67 - 10.05 = 56.95
        Assert.Equal(10.05m, quote.LongTermDiscount);
        Assert.Equal(56.95m, quote.Total);
    }
}
