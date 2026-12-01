using ToolShed;

namespace ToolShed.Tests;

public class LateFeeTests
{
    private static readonly DateOnly DueDate = new(2026, 3, 10);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Calculate_OnOrBeforeDueDate_IsFree(int daysFromDueDate)
    {
        var loan = CreateLoan();

        var fee = LateFee.Calculate(loan, DueDate.AddDays(daysFromDueDate));

        Assert.Equal(0m, fee);
    }

    [Fact]
    public void Calculate_OneDayLate_IsFree()
    {
        var loan = CreateLoan();

        var fee = LateFee.Calculate(loan, DueDate.AddDays(1));

        Assert.Equal(0m, fee);
    }

    [Fact]
    public void Calculate_TwoDaysLate_ChargesFiveZloty()
    {
        var loan = CreateLoan();

        var fee = LateFee.Calculate(loan, DueDate.AddDays(2));

        Assert.Equal(5m, fee);
    }

    [Fact]
    public void Calculate_ElevenDaysLate_ChargesExactlyFiftyZloty()
    {
        var loan = CreateLoan();

        var fee = LateFee.Calculate(loan, DueDate.AddDays(11));

        Assert.Equal(50m, fee);
    }

    [Fact]
    public void Calculate_MoreThanElevenDaysLate_CapsFeeAtFiftyZloty()
    {
        var loan = CreateLoan();

        var fee = LateFee.Calculate(loan, DueDate.AddDays(30));

        Assert.Equal(50m, fee);
    }

    private static Loan CreateLoan() => new()
    {
        PickupDate = DueDate.AddDays(-7),
        DueDate = DueDate,
    };
}
