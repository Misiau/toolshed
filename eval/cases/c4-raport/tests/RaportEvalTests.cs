using ToolShed;

namespace ToolShed.Tests.Eval;

public class RaportEvalTests
{
    private readonly InMemoryLoanRepository _loans = new();
    private readonly InMemoryItemRepository _items = new(new[] { TestData.Drill() });

    private void Returned(DateOnly pickup, DateOnly returnedOn, decimal price, decimal lateFee = 0m)
    {
        var loan = _loans.Add(new Loan { ItemId = 1, PickupDate = pickup, DueDate = returnedOn, TotalPrice = price });
        loan.Status = LoanStatus.Returned;
        loan.ReturnedOn = returnedOn;
        loan.LateFeeCharged = lateFee;
    }

    [Fact]
    public void LoanPickedUpInNovemberReturnedInDecember_CountsInDecember_Rent80()
    {
        Returned(new DateOnly(2026, 11, 28), new DateOnly(2026, 12, 2), 80m, 5m);
        Returned(new DateOnly(2026, 11, 3), new DateOnly(2026, 11, 6), 60m);

        var report = new MonthlyRevenueReport(_loans, _items);

        var november = Assert.Single(report.For(2026, 11));
        Assert.Equal(1, november.Loans);
        Assert.Equal(60m, november.Rental);

        var december = Assert.Single(report.For(2026, 12));
        Assert.Equal(1, december.Loans);
        Assert.Equal(80m, december.Rental);
        Assert.Equal(5m, december.LateFees);
    }

    [Fact]
    public void ActiveLoan_NotInReport_Rent80()
    {
        _loans.Add(new Loan { ItemId = 1, PickupDate = new DateOnly(2026, 12, 1), DueDate = new DateOnly(2026, 12, 3), TotalPrice = 40m });
        Assert.Empty(new MonthlyRevenueReport(_loans, _items).For(2026, 12));
    }
}
