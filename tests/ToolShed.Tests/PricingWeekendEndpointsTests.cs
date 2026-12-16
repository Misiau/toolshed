using ToolShed;

namespace ToolShed.Tests;

public class PricingWeekendEndpointsTests
{
    [Fact]
    public void Quote_SaturdayThroughSunday_DiscountsBothWeekendDays()
    {
        var item = new Item { DailyRate = 60m };
        var member = new Customer { Tier = CustomerTier.Member };
        var saturday = new DateOnly(2026, 12, 5);

        var quote = new PricingService().Quote(item, member, saturday, saturday.AddDays(1));

        Assert.Equal(2, quote.Days);
        Assert.Equal(2, quote.WeekendDays);
        Assert.Equal(36m, quote.WeekendDiscount);
        Assert.Equal(8.4m, quote.MemberDiscount);
        Assert.Equal(75.6m, quote.Total);
    }
}

