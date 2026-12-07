using ToolShed;

namespace ToolShed.Tests;

public class WeekendReturnDayPricingTests
{
    [Fact]
    public void Quote_MemberRentingSaturdayThroughSunday_DiscountsBothWeekendDays()
    {
        var item = new Item
        {
            Id = 8,
            Name = "Namiot 4-osobowy",
            DailyRate = 18m,
            ReplacementValue = 500m,
            MinimumDeposit = 50m
        };
        var saturday = new DateOnly(2026, 12, 5);

        var quote = new PricingService().Quote(item, TestData.Member(), saturday, saturday.AddDays(1));

        Assert.Equal(2, quote.WeekendDays);
        Assert.Equal(10.80m, quote.WeekendDiscount);
        Assert.Equal(2.52m, quote.MemberDiscount);
        Assert.Equal(22.68m, quote.Total);
    }
}
