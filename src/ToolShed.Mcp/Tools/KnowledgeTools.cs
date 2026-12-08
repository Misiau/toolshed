using System.ComponentModel;
using ModelContextProtocol.Server;
using ToolShed.Rag;

namespace ToolShed.Mcp.Tools;

[McpServerToolType]
public static class KnowledgeTools
{
    [McpServerTool(Name = "search_knowledge", ReadOnly = true)]
    [Description("Szuka w bazie wiedzy ToolShed (punkty, godziny, instrukcje sprzętu, procedury, cenniki, zmiany regulaminu, FAQ, maile, rozmowy z infolinii). " +
                 "Zwraca fragmenty dokumentów ze źródłem i metadanymi (daty, status). Starsze cenniki i aneksy też tu są: sprawdzaj daty obowiązywania. " +
                 "Nie liczy i nie wycenia: do cen użyj get_quote.")]
    public static async Task<SearchResult> SearchKnowledge(
        KnowledgeSearch search,
        [Description("Pytanie albo słowa kluczowe, po polsku.")] string query,
        [Description("Ile fragmentów zwrócić, 1-10. Domyślnie 5.")] int top = 5,
        CancellationToken ct = default)
    {
        var (hits, mode) = await search.SearchAsync(query, Math.Clamp(top, 1, 10), ct);
        return new SearchResult(mode, hits);
    }
}

public sealed record SearchResult(string Mode, IReadOnlyList<SearchHit> Fragments);
