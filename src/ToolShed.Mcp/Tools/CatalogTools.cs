using System.ComponentModel;
using System.Globalization;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace ToolShed.Mcp.Tools;

/// <summary>
/// Narzędzia katalogu i cennika. Model widzi tylko nazwę, opis i parametry (S04):
/// opis mówi, KIEDY użyć narzędzia i co zwraca, a nie jak jest zbudowane.
/// Parametry wstrzykiwane z DI (repozytoria, serwisy) nie trafiają do schematu narzędzia.
/// </summary>
[McpServerToolType]
public static class CatalogTools
{
    [McpServerTool(Name = "list_items", ReadOnly = true)]
    [Description("Lista sprzętu ToolShed: id, nazwa, kategoria, stawka dzienna w zł i czy można go wypożyczyć (sprzęt w naprawie nie). " +
                 "Użyj, gdy potrzebujesz id sprzętu do wyceny albo pytanie dotyczy oferty.")]
    public static IReadOnlyList<ItemInfo> ListItems(IItemRepository items) =>
        items.All().Select(i => new ItemInfo(i.Id, i.Name, i.Category.ToString(), i.DailyRate, i.IsRentable)).ToList();

    [McpServerTool(Name = "get_quote", ReadOnly = true)]
    [Description("Wycena wypożyczenia według regulaminu (RENT-12, RENT-30, RENT-31, RENT-32) i kaucja (RENT-40). " +
                 "Liczy dni włącznie z dniem odbioru i zwrotu, rabat weekendowy, rabat członkowski i minimum. " +
                 "Użyj zamiast liczenia samodzielnie. Daty w formacie RRRR-MM-DD.")]
    public static QuoteResult GetQuote(
        IItemRepository items,
        ICustomerRepository customers,
        PricingService pricing,
        [Description("Id sprzętu z list_items, np. 3 dla kosiarki.")] int itemId,
        [Description("Id klienta: 1 Anna (klub), 2 Piotr, 3 Kasia (klub), 4 Marek (zablokowany).")] int customerId,
        [Description("Dzień odbioru, RRRR-MM-DD.")] string from,
        [Description("Dzień zwrotu, RRRR-MM-DD, nie wcześniej niż odbiór.")] string to)
    {
        var item = items.Get(itemId) ?? throw new McpException($"Nie ma sprzętu o id {itemId}. Sprawdź list_items.");
        var customer = customers.Get(customerId) ?? throw new McpException($"Nie ma klienta o id {customerId}.");
        var f = ParseDate(from, nameof(from));
        var t = ParseDate(to, nameof(to));
        if (t < f) throw new McpException("Data zwrotu jest wcześniejsza niż data odbioru.");

        var q = pricing.Quote(item, customer, f, t);
        return new QuoteResult(item.Name, customer.Name, customer.IsMember, q.Days, q.WeekendDays,
            q.BasePrice, q.WeekendDiscount, q.MemberDiscount, q.Total, DepositPolicy.For(item, customer),
            item.IsRentable ? null : "Sprzęt jest w naprawie (RENT-52): wycena orientacyjna, nie można go teraz wypożyczyć.");
    }

    private static DateOnly ParseDate(string value, string name) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d
            : throw new McpException($"Parametr {name}: „{value}” to nie data w formacie RRRR-MM-DD.");
}

public sealed record ItemInfo(int Id, string Name, string Category, decimal DailyRate, bool Rentable);

public sealed record QuoteResult(
    string Item, string Customer, bool Member, int Days, int WeekendDays,
    decimal BasePrice, decimal WeekendDiscount, decimal MemberDiscount, decimal Total, decimal Deposit, string? Warning);
