using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using ToolShed;

namespace ToolShed.Mcp.Tools;

[McpServerToolType]
public static class CustomerTools
{
    [McpServerTool(Name = "customer_status", ReadOnly = true)]
    [Description("Sprawdza, czy klient może teraz wypożyczać zgodnie z regułą RENT-70. Użyj, gdy pytanie dotyczy uprawnień klienta. Uwzględnia zablokowanie przez obsługę i zaległy zwrot. Zwraca nazwę klienta, decyzję oraz powody odmowy.")]
    public static CustomerStatusResult GetCustomerStatus(
        ICustomerRepository customers,
        ILoanRepository loans,
        IClock clock,
        [Description("Id klienta z danych ToolShed, np. 2 dla Piotra.")] int customerId)
    {
        var customer = customers.Get(customerId)
            ?? throw new McpException($"Nie ma klienta o id {customerId}. Sprawdź dostępne id klientów.");

        var reasons = new List<string>();
        if (customer.IsBlocked)
        {
            reasons.Add("Klient jest zablokowany przez obsługę (RENT-70).");
        }

        reasons.AddRange(loans.ForCustomer(customer.Id)
            .Where(loan => loan.IsOverdue(clock.Today))
            .OrderBy(loan => loan.DueDate)
            .Select(loan => $"Zaległy zwrot: {loan.ItemName}, termin {loan.DueDate:yyyy-MM-dd} (RENT-70)."));

        return new CustomerStatusResult(customer.Id, customer.Name, reasons.Count == 0, reasons);
    }
}

public sealed record CustomerStatusResult(int CustomerId, string CustomerName, bool CanRent, IReadOnlyList<string> Reasons);
