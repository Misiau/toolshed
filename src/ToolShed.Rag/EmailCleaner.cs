namespace ToolShed.Rag;

public static class EmailCleaner
{
    public static string Clean(string content)
    {
        var kept = new List<string>();
        foreach (var line in content.Replace("\r\n", "\n").Split('\n'))
        {
            var trimmed = line.Trim();
            if (trimmed == "--" || trimmed.StartsWith("Wysłano z mojego telefonu", StringComparison.OrdinalIgnoreCase)) break;
            if (trimmed.StartsWith('>')) continue;
            kept.Add(line);
        }
        return string.Join('\n', kept).Trim();
    }
}
