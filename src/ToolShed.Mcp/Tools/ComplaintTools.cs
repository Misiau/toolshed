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
    [Description("Liczy reklamacje z bazy ToolShed dla wskazanego miesiąca (RRRR-MM). Użyj, gdy pytanie dotyczy liczby reklamacji. Może być też z opcjonalnym filtrem punktu lub statusu. Zwraca łączną liczbę reklamacji i podział według typu.")]
    public static ComplaintCount CountComplaints(
        ComplaintData data,
        [Description("Miesiąc RRRR-MM, np. 2026-10.")] string month,
        [Description("Opcjonalnie: punkt, np. Gdańsk.")] string? point = null,
        [Description("Opcjonalnie: status: uznana, odrzucona, w toku.")] string? status = null)
    {
        if (string.IsNullOrWhiteSpace(month) ||
            !DateOnly.TryParseExact($"{month}-01", "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var firstDay))
        {
            throw new McpException($"Miesiąc „{month}” ma nieprawidłowy format. Użyj formatu RRRR-MM, np. 2026-10.");
        }

        var normalizedPoint = string.IsNullOrWhiteSpace(point) ? null : point.Trim();
        var normalizedStatus = string.IsNullOrWhiteSpace(status) ? null : status.Trim();

        var matching = data.Rows.Where(complaint =>
            complaint.Date.Year == firstDay.Year &&
            complaint.Date.Month == firstDay.Month &&
            (normalizedPoint is null || string.Equals(complaint.Point, normalizedPoint, StringComparison.OrdinalIgnoreCase)) &&
            (normalizedStatus is null || string.Equals(complaint.Status, normalizedStatus, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var byType = matching
            .GroupBy(complaint => complaint.Type, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);

        return new ComplaintCount(month, normalizedPoint, normalizedStatus, matching.Count, byType);
    }
}

public sealed record ComplaintCount(string Month, string? Point, string? Status, int Count, IReadOnlyDictionary<string, int> ByType);
