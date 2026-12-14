using ToolShed;

namespace ToolShed.Tests.Eval;

public class KarencjaEvalTests
{
    private static Loan DueOn(DateOnly due) => new() { PickupDate = due.AddDays(-3), DueDate = due };

    [Theory]
    [InlineData(-2, 0)]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(2, 5)]
    [InlineData(5, 20)]
    [InlineData(30, 50)]
    public void LateFee_FollowsRent20(int daysAfterDue, int expected)
    {
        var due = TestData.Monday;
        Assert.Equal((decimal)expected, LateFee.Calculate(DueOn(due), due.AddDays(daysAfterDue)));
    }
}
