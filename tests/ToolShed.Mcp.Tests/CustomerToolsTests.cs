using System.ComponentModel;
using System.Reflection;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using ToolShed;
using ToolShed.Mcp.Tools;

namespace ToolShed.Mcp.Tests;

public class CustomerToolsTests
{
    private static readonly ICustomerRepository Customers = new InMemoryCustomerRepository(SampleData.Customers);

    [Fact]
    public void Customer_without_block_or_overdue_return_can_rent()
    {
        var result = CustomerTools.GetCustomerStatus(Customers, new InMemoryLoanRepository(), new FixedClock(new DateOnly(2026, 12, 12)), 1);

        Assert.True(result.CanRent);
        Assert.Empty(result.Reasons);
    }

    [Fact]
    public void Blocked_customer_cannot_rent_and_gets_a_reason()
    {
        var result = CustomerTools.GetCustomerStatus(Customers, new InMemoryLoanRepository(), new FixedClock(new DateOnly(2026, 12, 12)), 4);

        Assert.False(result.CanRent);
        Assert.Contains(result.Reasons, reason => reason.Contains("zablokowany", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Reasons, reason => reason.Contains("RENT-70", StringComparison.Ordinal));
    }

    [Fact]
    public void Customer_with_overdue_return_cannot_rent()
    {
        var today = new DateOnly(2026, 12, 12);
        var loans = new InMemoryLoanRepository();
        loans.Add(new Loan
        {
            CustomerId = 1,
            ItemName = "Drabina",
            PickupDate = today.AddDays(-5),
            DueDate = today.AddDays(-1),
        });

        var result = CustomerTools.GetCustomerStatus(Customers, loans, new FixedClock(today), 1);

        Assert.False(result.CanRent);
        Assert.Contains(result.Reasons, reason => reason.Contains("Drabina", StringComparison.Ordinal));
        Assert.Contains(result.Reasons, reason => reason.Contains("RENT-70", StringComparison.Ordinal));
    }

    [Fact]
    public void Unknown_customer_id_gives_readable_error()
    {
        var ex = Assert.Throws<McpException>(() =>
            CustomerTools.GetCustomerStatus(Customers, new InMemoryLoanRepository(), new FixedClock(new DateOnly(2026, 12, 12)), 999));

        Assert.Contains("999", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Customer_status_tool_has_a_real_description()
    {
        var description = typeof(CustomerTools).GetMethod(nameof(CustomerTools.GetCustomerStatus))!
            .GetCustomAttribute<DescriptionAttribute>()!.Description;

        Assert.True(description.Length > 40);
    }
}
