using System.ComponentModel;
using System.Globalization;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace ToolShed.Mcp.Tools;

/// <summary>
/// Projekt S06, zadanie R2: narzędzie, którego RAG nie zastąpi.
/// W S05 pytanie 10 („Ile reklamacji przyszło w październiku 2026?”) nie wyszło nikomu: RAG szuka fragmentów, nie liczy.
/// Dane są w docs/baza-wiedzy/dane/reklamacje-2026.csv i są już wczytane (ComplaintData).
/// </summary>
[McpServerToolType]
public static class ComplaintTools
{
    [McpServerTool(Name = "count_complaints", ReadOnly = true)]
    [Description("Policz reklamacje z lokalnego rejestru dla wskazanego miesiąca, gdy pytanie wymaga dokładnej liczby zamiast wyszukiwania opisów. Zwraca łączną liczbę oraz podział według typu; opcjonalnie zawęża wynik do punktu i statusu. Miesiąc podaj jako RRRR-MM, status: uznana, odrzucona albo w toku.")]
    public static ComplaintCount CountComplaints(
        ComplaintData data,
        [Description("Miesiąc RRRR-MM, np. 2026-10.")] string month,
        [Description("Opcjonalnie: punkt (miasto), np. Gdańsk.")] string? point = null,
        [Description("Opcjonalnie: status: uznana, odrzucona, w toku.")] string? status = null)
    {
        if (!DateOnly.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedMonth))
            throw new McpException($"Miesiąc „{month}” ma nieprawidłowy format. Użyj RRRR-MM, np. 2026-10.");

        var matches = data.Rows.Where(row =>
            row.Date.Year == parsedMonth.Year && row.Date.Month == parsedMonth.Month &&
            (string.IsNullOrWhiteSpace(point) || string.Equals(row.Point, point.Trim(), StringComparison.OrdinalIgnoreCase)) &&
            (string.IsNullOrWhiteSpace(status) || string.Equals(row.Status, status.Trim(), StringComparison.OrdinalIgnoreCase))).ToList();
        var byType = matches.GroupBy(row => row.Type, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);

        return new ComplaintCount(month, point, status, matches.Count, byType);
    }
}

public sealed record ComplaintCount(string Month, string? Point, string? Status, int Count, IReadOnlyDictionary<string, int> ByType);

