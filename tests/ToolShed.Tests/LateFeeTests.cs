using ToolShed;

namespace ToolShed.Tests;

public class LateFeeTests
{
    [Theory]
    // RENT-20: zwrot w terminie albo wcześniej: 0 zł.
    [InlineData(-1)] // dzień przed terminem
    [InlineData(0)]  // dokładnie w terminie
    public void Calculate_ReturnedOnDueDateOrEarlier_ReturnsZero(int daysLate)
    {
        var loan = new Loan
        {
            ItemName = "Wiertarka",
            PickupDate = TestData.Monday,
            DueDate = TestData.Monday.AddDays(6),
        };

        var returnedOn = loan.DueDate.AddDays(daysLate);

        Assert.Equal(0m, LateFee.Calculate(loan, returnedOn));
    }

    [Fact]
    public void Calculate_FirstLateDay_GraceDay_ReturnsZero()
    {
        // RENT-20: pierwszy dzień spóźnienia jest darmowy (przypadek graniczny).
        var loan = new Loan
        {
            ItemName = "Szlifierka",
            PickupDate = TestData.Monday,
            DueDate = TestData.Monday.AddDays(6),
        };

        var returnedOn = loan.DueDate.AddDays(1);

        Assert.Equal(0m, LateFee.Calculate(loan, returnedOn));
    }

    [Theory]
    // RENT-20: każdy kolejny dzień po karencji: 5 zł.
    [InlineData(2, 5)]  // pierwszy płatny dzień (graniczny)
    [InlineData(3, 10)]
    public void Calculate_AfterGraceDay_ChargesFivePerDay(int daysLate, decimal expectedFee)
    {
        var loan = new Loan
        {
            ItemName = "Młot udarowy",
            PickupDate = TestData.Monday,
            DueDate = TestData.Monday.AddDays(6),
        };

        var returnedOn = loan.DueDate.AddDays(daysLate);

        Assert.Equal(expectedFee, LateFee.Calculate(loan, returnedOn));
    }

    [Theory]
    // RENT-20: opłata nigdy nie przekracza 50 zł.
    [InlineData(11, 50)]  // dokładnie na granicy capa
    [InlineData(12, 50)]  // pierwszy dzień ponad cap
    [InlineData(100, 50)] // daleko ponad cap
    public void Calculate_FeeCap_ReturnsAtMostFifty(int daysLate, decimal expectedFee)
    {
        var loan = new Loan
        {
            ItemName = "Agregat",
            PickupDate = TestData.Monday,
            DueDate = TestData.Monday.AddDays(6),
        };

        var returnedOn = loan.DueDate.AddDays(daysLate);

        Assert.Equal(expectedFee, LateFee.Calculate(loan, returnedOn));
    }
}
