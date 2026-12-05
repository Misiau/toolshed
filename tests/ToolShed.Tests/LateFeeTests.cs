using ToolShed;

namespace ToolShed.Tests;

public class LateFeeTests
{
    [Fact]
    public void Calculate_WhenReturnedBeforeDueDate_ReturnsZero()
    {
        // RENT-20: zwrot w terminie albo wcześniej: 0 zł
        var loan = new Loan
        {
            PickupDate = new DateOnly(2026, 3, 1),
            DueDate = new DateOnly(2026, 3, 5)
        };

        var fee = LateFee.Calculate(loan, new DateOnly(2026, 3, 4));

        Assert.Equal(0m, fee);
    }

    [Fact]
    public void Calculate_WhenReturnedOnDueDate_ReturnsZero()
    {
        // RENT-20: zwrot w terminie albo wcześniej: 0 zł
        var loan = new Loan
        {
            PickupDate = new DateOnly(2026, 3, 1),
            DueDate = new DateOnly(2026, 3, 5)
        };

        var fee = LateFee.Calculate(loan, new DateOnly(2026, 3, 5));

        Assert.Equal(0m, fee);
    }

    [Fact]
    public void Calculate_WhenReturnedOneDayLate_ReturnsZeroDueToGracePeriod()
    {
        // RENT-20: pierwszy dzień spóźnienia jest darmowy (karencja)
        var loan = new Loan
        {
            PickupDate = new DateOnly(2026, 3, 1),
            DueDate = new DateOnly(2026, 3, 5)
        };

        var fee = LateFee.Calculate(loan, new DateOnly(2026, 3, 6));

        Assert.Equal(0m, fee);
    }

    [Fact]
    public void Calculate_WhenReturnedTwoDaysLate_ReturnsFive()
    {
        // RENT-20: każdy kolejny dzień: 5 zł (2 dni spóźnienia - 1 dzień karencji = 1 płatny dzień * 5 zł = 5 zł)
        var loan = new Loan
        {
            PickupDate = new DateOnly(2026, 3, 1),
            DueDate = new DateOnly(2026, 3, 5)
        };

        var fee = LateFee.Calculate(loan, new DateOnly(2026, 3, 7));

        Assert.Equal(5m, fee);
    }

    [Fact]
    public void Calculate_WhenReturnedMultipleDaysLate_ReturnsCorrectFee()
    {
        // RENT-20: 5 dni spóźnienia (DueDate = Mar 5, ReturnedOn = Mar 10 -> 5 dni spóźnienia, minus 1 dzień karencji = 4 płatne dni * 5 zł = 20 zł)
        var loan = new Loan
        {
            PickupDate = new DateOnly(2026, 3, 1),
            DueDate = new DateOnly(2026, 3, 5)
        };

        var fee = LateFee.Calculate(loan, new DateOnly(2026, 3, 10));

        Assert.Equal(20m, fee);
    }

    [Fact]
    public void Calculate_WhenFeeExceedsCap_ReturnsCapFifty()
    {
        // RENT-20: opłata za spóźnienie nigdy nie przekracza 50 zł
        // 12 dni spóźnienia -> (12 - 1) * 5 = 55 zł, powinno być ucięte do 50 zł
        var loan = new Loan
        {
            PickupDate = new DateOnly(2026, 3, 1),
            DueDate = new DateOnly(2026, 3, 5)
        };

        var fee = LateFee.Calculate(loan, new DateOnly(2026, 3, 17));

        Assert.Equal(50m, fee);
    }

    [Fact]
    public void Calculate_WhenFeeExactlyAtCap_ReturnsFifty()
    {
        // RENT-20: 11 dni spóźnienia -> (11 - 1) * 5 = 50 zł
        var loan = new Loan
        {
            PickupDate = new DateOnly(2026, 3, 1),
            DueDate = new DateOnly(2026, 3, 5)
        };

        var fee = LateFee.Calculate(loan, new DateOnly(2026, 3, 16));

        Assert.Equal(50m, fee);
    }
}
