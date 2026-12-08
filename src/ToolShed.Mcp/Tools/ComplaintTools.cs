using System.ComponentModel;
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
    // TODO R2: dopisz opis: kiedy model ma użyć narzędzia, co zwraca, jakie wartości przyjmują filtry.
    // Testy: tests/ToolShed.Mcp.Tests/Todo_CountComplaintsTests.cs (czerwone, dopóki nie zrobisz zadania).
    [McpServerTool(Name = "count_complaints", ReadOnly = true)]
    [Description("TODO")]
    public static ComplaintCount CountComplaints(
        ComplaintData data,
        [Description("Miesiąc RRRR-MM, np. 2026-10.")] string month,
        [Description("Opcjonalnie: punkt (miasto), np. Gdańsk.")] string? point = null,
        [Description("Opcjonalnie: status: uznana, odrzucona, w toku.")] string? status = null)
    {
        // TODO R2:
        // 1. Sprawdź format miesiąca; zły format = McpException z czytelnym komunikatem (model go zobaczy i poprawi wywołanie).
        // 2. Policz wiersze z danego miesiąca, z filtrami point i status (wielkość liter bez znaczenia).
        // 3. Zwróć liczbę i podział według typu reklamacji.
        throw new NotImplementedException("TODO R2: count_complaints");
    }
}

public sealed record ComplaintCount(string Month, string? Point, string? Status, int Count, IReadOnlyDictionary<string, int> ByType);
