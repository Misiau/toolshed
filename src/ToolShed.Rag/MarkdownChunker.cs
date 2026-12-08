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
        if (source.Split('/').Contains("maile", StringComparer.OrdinalIgnoreCase))
            lines = EmailCleaner.Clean(string.Join('\n', lines)).Split('\n').ToList();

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

        var chunks = new List<KnowledgeChunk>();
        foreach (var (h, b) in sections)
        {
            var text = b.Trim();
            if (text.Length == 0) continue;
            foreach (var part in SplitLong(text, maxChars))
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
