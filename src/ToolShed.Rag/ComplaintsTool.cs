using System.ComponentModel;
using System.Text;
using Microsoft.Extensions.AI;

namespace ToolShed.Rag;

/// <summary>
/// Narzędzie dla modelu: liczy reklamacje z arkusza docs/baza-wiedzy/dane/reklamacje-2026.csv.
/// RAG nie policzy wierszy tabeli (fragmenty to tekst, nie dane), więc pytania „ile…” obsługuje zwykły kod.
/// </summary>
public sealed class ComplaintsTool(RagOptions options)
{
    public const string Name = "policz_reklamacje";
    public const string RelativePath = "docs/baza-wiedzy/dane/reklamacje-2026.csv";

    public sealed record Complaint(string Date, string Point, string Equipment, string Type, string Status);

    public IReadOnlyList<Complaint> Load()
    {
        var path = Path.Combine(options.RepoRoot, RelativePath);
        return File.ReadLines(path)
            .Skip(1)
            .Select(l => l.Split(';'))
            .Where(p => p.Length >= 5)
            .Select(p => new Complaint(p[0].Trim(), p[1].Trim(), p[2].Trim(), p[3].Trim(), p[4].Trim()))
            .ToList();
    }

    [Description("Liczy reklamacje z arkusza reklamacji 2026 i zwraca liczbę oraz pasujące wiersze. Puste filtry = bez filtra.")]
    public string Count(
        [Description("Miesiąc w formacie RRRR-MM, np. 2026-10")] string? miesiac = null,
        [Description("Miasto punktu: Warszawa, Kraków, Gdańsk, Poznań, Wrocław")] string? punkt = null,
        [Description("Nazwa sprzętu albo jej część, np. kosiarka")] string? sprzet = null,
        [Description("Typ reklamacji: usterka, czystość, obsługa, brak elementu, naliczona opłata")] string? typ = null,
        [Description("Status: uznana, odrzucona, w toku")] string? status = null)
    {
        var rows = Load().Where(c =>
                (string.IsNullOrWhiteSpace(miesiac) || c.Date.StartsWith(miesiac.Trim(), StringComparison.Ordinal))
                && Matches(c.Point, punkt) && Matches(c.Equipment, sprzet)
                && Matches(c.Type, typ) && Matches(c.Status, status))
            .ToList();

        var sb = new StringBuilder($"Źródło: {RelativePath}. Liczba reklamacji: {rows.Count}.\n");
        foreach (var c in rows) sb.Append($"{c.Date}; {c.Point}; {c.Equipment}; {c.Type}; {c.Status}\n");
        return sb.ToString();
    }

    public AIFunction AsAIFunction() => AIFunctionFactory.Create(Count, Name,
        "Liczy reklamacje klientów z arkusza reklamacji 2026 (data, punkt, sprzęt, typ, status). " +
        "Użyj do pytań o liczbę, statystykę albo listę reklamacji.");

    private static bool Matches(string value, string? filter) =>
        string.IsNullOrWhiteSpace(filter) || value.Contains(filter.Trim(), StringComparison.OrdinalIgnoreCase);
}
