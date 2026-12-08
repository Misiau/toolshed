using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;

namespace ToolShed.Rag;

/// <summary>
/// Narzędzie dla modelu: liczy cenę wypożyczenia według regulaminu (docs/regulamin.md) i cennika obowiązującego dziś.
/// Model myli się w liczeniu dni („od soboty do niedzieli” = 1 dzień), więc daty i kwoty liczy kod.
/// RENT-12 dni włącznie z odbiorem i zwrotem; RENT-13 najwyżej 30 dni, odbiór nie w przeszłości;
/// RENT-30 dni weekendowe 30% taniej, także dzień odbioru i zwrotu; RENT-31 klub: 10% od kwoty po rabacie weekendowym;
/// RENT-32 minimum 15 zł; RENT-40 klub bez kaucji, pozostali co najmniej minimalna kaucja egzemplarza.
/// Uwaga: nie używamy ToolShed.PricingService, bo pomija dzień zwrotu przy liczeniu dni weekendowych (sprzeczne z RENT-30).
/// </summary>
public sealed partial class PriceTool(RagOptions options)
{
    public const string Name = "policz_cene";
    public const string PriceListFolder = "docs/baza-wiedzy/cenniki";

    public const decimal WeekendDiscountRate = 0.30m;
    public const decimal MemberDiscountRate = 0.10m;
    public const decimal MinimumCharge = 15m;
    public const int MaxDays = 30;

    public sealed record PriceListItem(string Equipment, decimal DailyRate, decimal MinimumDeposit, string Source);

    public sealed record Quote(
        PriceListItem Item, DateOnly From, DateOnly To, int Days, int WeekendDays,
        decimal BasePrice, decimal WeekendDiscount, decimal MemberDiscount, decimal Total, decimal? Deposit);

    private DateOnly Today => options.Today ?? DateOnly.FromDateTime(DateTime.Now);

    /// <summary>Wiersze „Sprzęt; Stawka; Minimalna kaucja” z cenników obowiązujących dziś (archiwalne odpadają).</summary>
    public IReadOnlyList<PriceListItem> LoadPriceList()
    {
        var folder = Path.Combine(options.RepoRoot, PriceListFolder);
        var items = new List<PriceListItem>();
        foreach (var file in Directory.EnumerateFiles(folder, "*.md").Order())
        {
            var source = Path.GetRelativePath(options.RepoRoot, file).Replace('\\', '/');
            foreach (var c in MarkdownChunker.Chunk(source, File.ReadAllText(file)))
            {
                if (!DocumentValidity.IsCurrent(c.Metadata, Today)) continue;
                var m = PriceRow().Match(c.Text);
                if (!m.Success) continue;
                items.Add(new PriceListItem(
                    m.Groups["name"].Value.Trim(),
                    decimal.Parse(m.Groups["rate"].Value, CultureInfo.InvariantCulture),
                    m.Groups["deposit"].Success ? decimal.Parse(m.Groups["deposit"].Value, CultureInfo.InvariantCulture) : 0m,
                    source));
            }
        }
        return items;
    }

    /// <summary>Szuka sprzętu po nazwie, także w innej formie („kosiarkę” → „Kosiarka spalinowa”).</summary>
    public PriceListItem? Find(string equipment)
    {
        var list = LoadPriceList();
        var exact = list.FirstOrDefault(i => i.Equipment.Contains(equipment.Trim(), StringComparison.OrdinalIgnoreCase));
        if (exact != null) return exact;

        var wanted = KeywordIndex.Tokenize(equipment).ToHashSet();
        return list
            .Select(i => (Item: i, Hits: KeywordIndex.Tokenize(i.Equipment).Count(wanted.Contains)))
            .Where(x => x.Hits > 0)
            .OrderByDescending(x => x.Hits)
            .Select(x => x.Item)
            .FirstOrDefault();
    }

    public Quote Calculate(PriceListItem item, DateOnly from, DateOnly to, bool member)
    {
        if (to < from) throw new ArgumentException("Data zwrotu nie może być wcześniejsza niż data odbioru.");
        if (from < Today) throw new ArgumentException($"RENT-13: odbiór nie może być w przeszłości (dziś jest {Today:yyyy-MM-dd}).");

        var days = to.DayNumber - from.DayNumber + 1; // RENT-12: włącznie z dniem odbioru i zwrotu
        if (days > MaxDays) throw new ArgumentException($"RENT-13: wypożyczenie trwa najwyżej {MaxDays} dni (podano {days}).");

        var weekendDays = 0;
        for (var d = from; d <= to; d = d.AddDays(1)) // RENT-30: także dzień odbioru i dzień zwrotu
            if (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) weekendDays++;

        var basePrice = days * item.DailyRate;
        var weekendDiscount = weekendDays * item.DailyRate * WeekendDiscountRate;
        var afterWeekend = basePrice - weekendDiscount;
        var memberDiscount = member ? afterWeekend * MemberDiscountRate : 0m; // RENT-31
        var total = Math.Max(afterWeekend - memberDiscount, MinimumCharge);   // RENT-32

        // RENT-40: znamy tylko minimalną kaucję z cennika; 20% wartości odtworzeniowej nie ma w dokumentach.
        decimal? deposit = member ? 0m : Math.Ceiling(item.MinimumDeposit / 10m) * 10m;

        return new Quote(item, from, to, days, weekendDays,
            Round(basePrice), Round(weekendDiscount), Round(memberDiscount), Round(total), deposit);
    }

    [Description("Liczy cenę wypożyczenia sprzętu za okres według regulaminu i cennika obowiązującego dziś.")]
    public string Price(
        [Description("Nazwa sprzętu, np. kosiarka spalinowa, wiertarka udarowa, namiot")] string sprzet,
        [Description("Dzień odbioru, format RRRR-MM-DD")] string odbior,
        [Description("Dzień zwrotu, format RRRR-MM-DD (włącznie)")] string zwrot,
        [Description("Czy klient jest członkiem klubu (zielona karta)")] bool czlonekKlubu = false)
    {
        var item = Find(sprzet);
        if (item is null)
            return $"Nie znalazłem „{sprzet}” w cenniku. Dostępny sprzęt: {string.Join(", ", LoadPriceList().Select(i => i.Equipment))}.";
        if (!DateOnly.TryParseExact(odbior, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var from)
            || !DateOnly.TryParseExact(zwrot, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var to))
            return "Daty podaj w formacie RRRR-MM-DD.";

        Quote q;
        try { q = Calculate(item, from, to, czlonekKlubu); }
        catch (ArgumentException ex) { return "Nie da się policzyć ceny: " + ex.Message; }

        var pl = CultureInfo.GetCultureInfo("pl-PL");
        var sb = new StringBuilder();
        sb.Append($"Źródło: {item.Source}, regulamin RENT-12, RENT-30, RENT-31, RENT-32, RENT-40.\n");
        sb.Append($"Sprzęt: {item.Equipment}, stawka dzienna {Zl(item.DailyRate)}.\n");
        sb.Append($"Okres: {q.From:yyyy-MM-dd} ({q.From.ToString("dddd", pl)}) – {q.To:yyyy-MM-dd} ({q.To.ToString("dddd", pl)}), " +
                  $"{q.Days} dni (liczone włącznie), w tym dni weekendowych: {q.WeekendDays}.\n");
        sb.Append($"Cena bazowa: {q.Days} × {Zl(item.DailyRate)} = {Zl(q.BasePrice)}.\n");
        sb.Append($"Rabat weekendowy 30%: −{Zl(q.WeekendDiscount)}.\n");
        if (czlonekKlubu) sb.Append($"Rabat członkowski 10% od kwoty po rabacie weekendowym: −{Zl(q.MemberDiscount)}.\n");
        sb.Append($"Do zapłaty: {Zl(q.Total)}" + (q.Total == MinimumCharge ? " (minimalna opłata, RENT-32)" : "") + ".\n");
        sb.Append(czlonekKlubu
            ? "Kaucja: 0 zł (członkowie klubu nie płacą kaucji).\n"
            : $"Kaucja: co najmniej {Zl(q.Deposit ?? 0)} (minimalna kaucja; może być wyższa: 20% wartości odtworzeniowej, RENT-40).\n");
        return sb.ToString();
    }

    public AIFunction AsAIFunction() => AIFunctionFactory.Create(Price, Name,
        "Liczy cenę wypożyczenia za konkretny okres: dni włącznie z odbiorem i zwrotem, rabat weekendowy, rabat klubowy, " +
        "minimalna opłata i kaucja. Użyj zawsze, gdy pytanie dotyczy kwoty za wypożyczenie na konkretne dni.");

    private static decimal Round(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

    private static string Zl(decimal v) => v.ToString("0.00", CultureInfo.GetCultureInfo("pl-PL")) + " zł";

    [GeneratedRegex(@"Sprzęt: (?<name>[^;\n]+); Stawka: (?<rate>\d+(\.\d+)?)(; Minimalna kaucja: (?<deposit>\d+(\.\d+)?))?")]
    private static partial Regex PriceRow();
}
