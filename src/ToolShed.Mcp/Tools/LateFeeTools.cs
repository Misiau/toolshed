using System.ComponentModel;
using System.Globalization;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace ToolShed.Mcp.Tools;

[McpServerToolType]
public static class LateFeeTools
{
    [McpServerTool(Name = "late_fee", ReadOnly = true)]
    [Description("Oblicza opłatę za spóźniony zwrot według RENT-20, gdy trzeba ustalić kwotę należną za konkretne wypożyczenie. Zwraca liczbę dni spóźnienia i opłatę w złotych; pierwszy dzień jest bezpłatny, kolejne kosztują 5 zł, maksymalnie 50 zł. Podaj obie daty jako RRRR-MM-DD.")]
    public static LateFeeResult CalculateLateFee(
        [Description("Umowny termin zwrotu, format RRRR-MM-DD.")] string dueDate,
        [Description("Rzeczywista data zwrotu, format RRRR-MM-DD.")] string returnedOn)
    {
        var due = ParseDate(dueDate, nameof(dueDate));
        var returned = ParseDate(returnedOn, nameof(returnedOn));
        var daysLate = Math.Max(0, returned.DayNumber - due.DayNumber);
        var loan = new ToolShed.Loan { DueDate = due };
        return new LateFeeResult(daysLate, ToolShed.LateFee.Calculate(loan, returned));
    }

    private static DateOnly ParseDate(string value, string name) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : throw new McpException($"Parametr {name}: podaj datę w formacie RRRR-MM-DD, np. 2026-12-15.");
}

public sealed record LateFeeResult(int DaysLate, decimal Fee);

