using System.Text;

namespace ToolShed.Rag;

/// <summary>
/// Dzieli plik Markdown na fragmenty: po nagłówkach ## i ###, a za długie sekcje dodatkowo po akapitach.
/// Każdy fragment zaczyna się od „Tytuł > Nagłówek”, żeby wyrwany z dokumentu nadal mówił, czego dotyczy.
/// </summary>
public static class MarkdownChunker
{
    public static List<KnowledgeChunk> Chunk(string source, string content, int maxChars = 1500)
    {
        var lines = content.Replace("\r\n", "\n").Split('\n').ToList();
        var front = ReadFrontmatter(lines);

        var title = lines.FirstOrDefault(l => l.StartsWith("# "))?[2..].Trim()
                    ?? Path.GetFileNameWithoutExtension(source);

        var sections = new List<(string Heading, string Body)>();
        var heading = "";
        var body = new StringBuilder();
        foreach (var line in lines)
        {
            if (line.StartsWith("# ")) continue;
            if (line.StartsWith("## ") || line.StartsWith("### "))
            {
                sections.Add((heading, body.ToString()));
                heading = line.TrimStart('#').Trim();
                body.Clear();
                continue;
            }
            body.Append(line).Append('\n');
        }
        sections.Add((heading, body.ToString()));

        var isMail = front.GetValueOrDefault("typ", "") == "mail";
        var chunks = new List<KnowledgeChunk>();
        foreach (var (h, b) in sections)
        {
            var text = isMail ? MailCleaner.Clean(b) : b.Trim();
            if (text.Length == 0) continue;

            // Tabela: jeden wiersz = jeden fragment („Sprzęt: Kosiarka spalinowa; Stawka: 60”), reszta sekcji osobno.
            var (prose, rows) = isMail ? (text, new List<string>()) : SplitTables(text);
            var parts = (prose.Length > 0 ? SplitLong(prose, maxChars) : []).Concat(rows);
            foreach (var part in parts)
            {
                var prefix = h.Length > 0 ? $"{title} > {h}" : title;
                chunks.Add(new KnowledgeChunk
                {
                    Id = $"{source}#{chunks.Count}",
                    Source = source,
                    Title = title,
                    Heading = h,
                    Type = front.GetValueOrDefault("typ", ""),
                    Metadata = string.Join("; ", front.Select(kv => $"{kv.Key}: {kv.Value}")),
                    Text = $"{prefix}\n\n{part}",
                });
            }
        }
        return chunks;
    }

    /// <summary>Czyta blok „---” na początku pliku (frontmatter) i usuwa go z linii.</summary>
    private static Dictionary<string, string> ReadFrontmatter(List<string> lines)
    {
        var result = new Dictionary<string, string>();
        if (lines.Count == 0 || lines[0].Trim() != "---") return result;
        var end = lines.FindIndex(1, l => l.Trim() == "---");
        if (end < 0) return result;
        foreach (var l in lines.Skip(1).Take(end - 1))
        {
            var i = l.IndexOf(':');
            if (i > 0) result[l[..i].Trim()] = l[(i + 1)..].Trim();
        }
        lines.RemoveRange(0, end + 1);
        return result;
    }

    /// <summary>
    /// Wyjmuje z sekcji tabele Markdown (wiersz nagłówka + „|---|”) i zamienia każdy wiersz danych na tekst
    /// „Nagłówek: wartość; …”. Cała tabela w jednym fragmencie ma wektor uśredniony z wielu pozycji
    /// (cennik: 8 sprzętów) i przegrywa z krótkim mailem o jednej cenie. Zwraca tekst bez tabel i listę wierszy.
    /// </summary>
    internal static (string Prose, List<string> Rows) SplitTables(string text)
    {
        var lines = text.Split('\n');
        var prose = new StringBuilder();
        var rows = new List<string>();
        for (var i = 0; i < lines.Length; i++)
        {
            if (!IsTableLine(lines[i]) || i + 1 >= lines.Length || !IsSeparator(lines[i + 1]))
            {
                prose.Append(lines[i]).Append('\n');
                continue;
            }

            var headers = Cells(lines[i]);
            i += 2;
            for (; i < lines.Length && IsTableLine(lines[i]); i++)
            {
                var row = headers.Zip(Cells(lines[i]))
                    .Where(p => p.Second.Length > 0)
                    .Select(p => p.First.Length > 0 ? $"{p.First}: {p.Second}" : p.Second);
                var joined = string.Join("; ", row);
                if (joined.Length > 0) rows.Add(joined);
            }
            i--;
        }
        return (prose.ToString().Trim(), rows);
    }

    private static bool IsTableLine(string line) => line.TrimStart().StartsWith('|');

    private static bool IsSeparator(string line) =>
        IsTableLine(line) && line.Trim().Trim('|').Split('|').All(c => c.Trim().Trim(':').Length > 0 && c.Trim().Trim(':').All(ch => ch == '-'));

    private static List<string> Cells(string line) =>
        line.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToList();

    /// <summary>Za długą sekcję tnie po akapitach, nie w połowie zdania.</summary>
    private static IEnumerable<string> SplitLong(string text, int maxChars)
    {
        if (text.Length <= maxChars) { yield return text; yield break; }
        var current = new StringBuilder();
        foreach (var para in text.Split("\n\n"))
        {
            if (current.Length > 0 && current.Length + para.Length > maxChars)
            {
                yield return current.ToString().Trim();
                current.Clear();
            }
            current.Append(para).Append("\n\n");
        }
        if (current.Length > 0) yield return current.ToString().Trim();
    }
}
