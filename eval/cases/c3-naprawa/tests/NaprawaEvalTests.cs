using ToolShed;

namespace ToolShed.Tests.Eval;

public class NaprawaEvalTests
{
    private static Item Washer(ItemCondition condition) => new()
    {
        Id = 9, Name = "Myjka ciśnieniowa", Category = ItemCategory.Cleaning, DailyRate = 40m,
        ReplacementValue = 900m, MinimumDeposit = 150m, Condition = condition,
    };

    private static AvailabilityService Service() => new(new InMemoryLoanRepository(), new InMemoryReservationRepository());

    [Fact]
    public void ItemInRepair_NotAvailable_Rent52()
    {
        Assert.False(Service().IsAvailable(Washer(ItemCondition.InRepair), TestData.Monday, TestData.Monday.AddDays(2)));
    }

    [Theory]
    [InlineData(ItemCondition.New)]
    [InlineData(ItemCondition.Good)]
    [InlineData(ItemCondition.Worn)]
    public void FreeItemNotInRepair_Available(ItemCondition condition)
    {
        Assert.True(Service().IsAvailable(Washer(condition), TestData.Monday, TestData.Monday.AddDays(2)));
    }
}
