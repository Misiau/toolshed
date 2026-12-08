namespace ToolShed.Mcp;

/// <summary>Jeden wiersz z docs/baza-wiedzy/dane/reklamacje-2026.csv.</summary>
public sealed record Complaint(DateOnly Date, string Point, string Item, string Type, string Status);

/// <summary>Reklamacje wczytane z CSV (separator „;”, nagłówek: data;punkt;sprzet;typ;status).</summary>
public sealed class ComplaintData(IReadOnlyList<Complaint> rows)
{
    public IReadOnlyList<Complaint> Rows { get; } = rows;

    public static ComplaintData Load(string path)
    {
        if (!File.Exists(path)) return new ComplaintData([]);
        var rows = File.ReadLines(path)
            .Skip(1)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(l => l.Split(';'))
            .Select(p => new Complaint(DateOnly.Parse(p[0]), p[1], p[2], p[3], p[4]))
            .ToList();
        return new ComplaintData(rows);
    }
}
