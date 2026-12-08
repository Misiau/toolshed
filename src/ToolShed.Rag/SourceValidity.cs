using System.Globalization;

namespace ToolShed.Rag;

public static class SourceValidity
{
    public static bool IsValid(string metadata, DateOnly asOfDate)
    {
        var fields = metadata.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => part.Split(':', 2, StringSplitOptions.TrimEntries))
            .Where(pair => pair.Length == 2)
            .ToDictionary(pair => pair[0], pair => pair[1], StringComparer.OrdinalIgnoreCase);

        if (fields.TryGetValue("status", out var status) && status.Equals("archiwalny", StringComparison.OrdinalIgnoreCase))
            return false;
        if (TryDate(fields, "obowiazuje_do", out var endDate) && endDate < asOfDate)
            return false;
        if (TryDate(fields, "obowiazuje_od", out var startDate) && startDate > asOfDate)
            return false;
        return true;
    }

    private static bool TryDate(IReadOnlyDictionary<string, string> fields, string key, out DateOnly date)
    {
        date = default;
        return fields.TryGetValue(key, out var value) &&
               DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }
}
