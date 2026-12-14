using ToolShed;

namespace ToolShed.Tests.Eval;

public class KaucjaEvalTests
{
    private static Item Grinder(decimal value, decimal minimum) => new()
    {
        Id = 7, Name = "Szlifierka", Category = ItemCategory.PowerTools, DailyRate = 25m,
        ReplacementValue = value, MinimumDeposit = minimum,
    };

    [Theory]
    [InlineData(455, 50, 100)]
    [InlineData(450, 50, 90)]
    [InlineData(401, 0, 90)]
    [InlineData(300, 100, 100)]
    [InlineData(300, 95, 100)]
    public void Deposit_RoundsUpToFullTens_Rent40(int value, int minimum, int expected)
    {
        Assert.Equal((decimal)expected, DepositPolicy.For(Grinder(value, minimum), TestData.Standard()));
    }

    [Fact]
    public void Member_PaysNoDeposit_Rent40()
    {
        Assert.Equal(0m, DepositPolicy.For(Grinder(455, 50), TestData.Member()));
    }
}
