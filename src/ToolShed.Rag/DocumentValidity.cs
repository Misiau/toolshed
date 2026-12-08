using System.Globalization;

namespace ToolShed.Rag;

/// <summary>
/// Metadane z frontmattera (KnowledgeChunk.Metadata, „klucz: wartość; …”): czy dokument obowiązuje dziś
/// i które pola pokazać modelowi przy fragmencie.
/// </summary>
public static class DocumentValidity
{
    /// <summary>Pola, które pomagają modelowi ocenić aktualność. Adresy mailowe (od, do) pomijamy.</summary>
    private static readonly string[] PromptKeys = ["typ", "data", "obowiazuje_od", "obowiazuje_do", "status", "aktualizacja"];

    public static Dictionary<string, string> Parse(string metadata)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in metadata.Split("; ", StringSplitOptions.RemoveEmptyEntries))
        {
            var i = part.IndexOf(':');
            if (i > 0) result[part[..i].Trim()] = part[(i + 1)..].Trim();
        }
        return result;
    }

    /// <summary>
    /// Fałsz dla dokumentów archiwalnych (status: archiwalny), wygasłych (obowiazuje_do przed dziś)
    /// i jeszcze nieobowiązujących (obowiazuje_od po dziś). Brak dat = dokument obowiązuje.
    /// </summary>
    public static bool IsCurrent(string metadata, DateOnly today)
    {
        var m = Parse(metadata);
        if (m.TryGetValue("status", out var status) && status.Equals("archiwalny", StringComparison.OrdinalIgnoreCase))
            return false;
        if (TryDate(m, "obowiazuje_do", out var to) && to < today) return false;
        if (TryDate(m, "obowiazuje_od", out var from) && from > today) return false;
        return true;
    }

    /// <summary>Metadane do promptu, np. „typ: mail; data: 2026-11-27”.</summary>
    public static string ForPrompt(string metadata)
    {
        var m = Parse(metadata);
        return string.Join("; ", PromptKeys
            .Where(k => m.TryGetValue(k, out var v) && v.Length > 0)
            .Select(k => $"{k}: {m[k]}"));
    }

    private static bool TryDate(Dictionary<string, string> m, string key, out DateOnly date)
    {
        date = default;
        return m.TryGetValue(key, out var v)
               && DateOnly.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }
}
