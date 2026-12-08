using System.Text;
using System.Text.RegularExpressions;

namespace ToolShed.Rag;

/// <summary>
/// Czyści treść maila przed embeddingiem: usuwa stopkę firmy, podpisy i formułki („Wysłano z mojego telefonu…”),
/// a cytowaną wiadomość klienta zostawia jako „Wiadomość klienta (imię, data):” bez znaków „&gt;”.
/// Stopki są w każdym mailu takie same, więc bez czyszczenia maile są do siebie podobne przez stopkę, nie przez treść.
/// </summary>
public static partial class MailCleaner
{
    /// <summary>Znacznik początku cytowanej wiadomości klienta w oczyszczonym tekście.</summary>
    public const string QuoteMarker = "Wiadomość klienta";

    public static string Clean(string body)
    {
        var lines = body.Replace("\r\n", "\n").Split('\n');
        var reply = new StringBuilder();
        var quote = new StringBuilder();
        var quoteHeader = "";
        var inSignature = false;
        var inQuote = false;
        var quoteSignature = false;

        foreach (var raw in lines)
        {
            if (raw.StartsWith('>'))
            {
                inQuote = true;
                var line = QuotePrefix().Replace(raw, "");
                if (quoteSignature) continue;
                if (line.Trim() == "--") { quoteSignature = true; continue; }
                var header = QuoteHeader().Match(line);
                if (header.Success)
                {
                    quoteHeader = $"{QuoteMarker} ({header.Groups["name"].Value.Trim()}, {header.Groups["date"].Value}):";
                    continue;
                }
                if (!IsBoilerplate(line)) quote.Append(line).Append('\n');
                continue;
            }

            if (inQuote) continue;
            if (raw.Trim() == "--") { inSignature = true; continue; }
            if (inSignature || IsBoilerplate(raw)) continue;
            reply.Append(raw).Append('\n');
        }

        var result = reply.ToString().Trim();
        var quoted = quote.ToString().Trim();
        if (quoted.Length > 0)
            result += $"\n\n{(quoteHeader.Length > 0 ? quoteHeader : QuoteMarker + ":")}\n{quoted}";
        return result;
    }

    /// <summary>Część tekstu bez cytatu: dwa maile z tą samą odpowiedzią na to samo pytanie mają ten sam klucz.</summary>
    public static string ReplyKey(string text)
    {
        var i = text.IndexOf("\n\n" + QuoteMarker, StringComparison.Ordinal);
        return i < 0 ? text : text[..i];
    }

    private static bool IsBoilerplate(string line) =>
        line.Contains("Wysłano z mojego telefonu", StringComparison.OrdinalIgnoreCase)
        || line.Contains("może zawierać informacje poufne", StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"^(>\s?)+")]
    private static partial Regex QuotePrefix();

    [GeneratedRegex(@"^W dniu (?<date>\d{4}-\d{2}-\d{2}) (?<name>[^<]+?)\s*(<[^>]*>)?\s*napisał\(a\):\s*$")]
    private static partial Regex QuoteHeader();
}
