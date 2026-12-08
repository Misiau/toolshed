using ToolShed;

namespace ToolShed.Tests;

/// <summary>
/// Zgłoszenie #6, RENT-33: od 7 dni wypożyczenia 15% rabatu od ceny bazowej.
/// Nie łączy się z RENT-30/RENT-31: klient płaci korzystniejszy wariant (decyzja właściciela).
/// Obowiązuje dla odbioru od 14 grudnia 2026.
/// </summary>
public class LongRentalDiscountPricingTests
{
    private readonly PricingService _pricing = new();

    // 14 grudnia 2026 to poniedziałek, pierwszy dzień obowiązywania RENT-33.
    private static readonly DateOnly StartMonday = new(2026, 12, 14);

    [Fact]
    public void Quote_StandardSevenDays_LongRentalDiscountBeatsWeekend()
    {
        // 7 × 20 = 140; weekendowy: 140 − 12 = 128; długoterminowy: 140 − 21 = 119 → 119
        var quote = _pricing.Quote(TestData.Drill(), TestData.Standard(), StartMonday, StartMonday.AddDays(6));

        Assert.Equal(7, quote.Days);
        Assert.Equal(21m, quote.LongRentalDiscount);
        Assert.Equal(0m, quote.WeekendDiscount);
        Assert.Equal(0m, quote.MemberDiscount);
        Assert.Equal(119m, quote.Total);
    }

    [Fact]
    public void Quote_SixDays_NoLongRentalDiscount()
    {
        // 6 × 20 = 120, sobota −6 → 114
        var quote = _pricing.Quote(TestData.Drill(), TestData.Standard(), StartMonday, StartMonday.AddDays(5));

        Assert.Equal(0m, quote.LongRentalDiscount);
        Assert.Equal(6m, quote.WeekendDiscount);
        Assert.Equal(114m, quote.Total);
    }

    [Fact]
    public void Quote_MemberSevenDays_WeekendAndMemberWhenCheaper()
    {
        // 140 − 12 = 128, −10% = 115,20 < 119 → zostają RENT-30 i RENT-31
        var quote = _pricing.Quote(TestData.Drill(), TestData.Member(), StartMonday, StartMonday.AddDays(6));

        Assert.Equal(0m, quote.LongRentalDiscount);
        Assert.Equal(12m, quote.WeekendDiscount);
        Assert.Equal(12.80m, quote.MemberDiscount);
        Assert.Equal(115.20m, quote.Total);
    }

    [Fact]
    public void Quote_MemberTwelveDays_LongRentalWhenCheaper()
    {
        // 12 × 20 = 240; 240 − 12 = 228, −10% = 205,20; długoterminowy: 240 − 36 = 204 → 204
        var quote = _pricing.Quote(TestData.Drill(), TestData.Member(), StartMonday, StartMonday.AddDays(11));

        Assert.Equal(36m, quote.LongRentalDiscount);
        Assert.Equal(0m, quote.WeekendDiscount);
        Assert.Equal(0m, quote.MemberDiscount);
        Assert.Equal(204m, quote.Total);
    }

    [Fact]
    public void Quote_PickupBeforeEffectiveDate_NoLongRentalDiscount()
    {
        // odbiór w niedzielę 13.12, 7 dni: 140 − 2 weekendowe (13.12, 19.12) × 6 = 128
        var pickup = StartMonday.AddDays(-1);
        var quote = _pricing.Quote(TestData.Drill(), TestData.Standard(), pickup, pickup.AddDays(6));

        Assert.Equal(0m, quote.LongRentalDiscount);
        Assert.Equal(128m, quote.Total);
    }

    [Fact]
    public void Quote_LongRentalBelowMinimum_MinimumChargeApplies()
    {
        // RENT-32: 7 × 2 = 14, −15% = 11,90 → 15
        var quote = _pricing.Quote(TestData.Drill(dailyRate: 2m), TestData.Standard(), StartMonday, StartMonday.AddDays(6));

        Assert.Equal(2.10m, quote.LongRentalDiscount);
        Assert.Equal(0m, quote.WeekendDiscount);
        Assert.Equal(15m, quote.Total);
    }

    [Fact]
    public void Quote_LongRental_BreakdownSumsToTotal()
    {
        // 7 × 20,30 = 142,10; 15% = 21,315 → 21,32; total = 142,10 − 21,32 = 120,78
        var quote = _pricing.Quote(TestData.Drill(dailyRate: 20.30m), TestData.Standard(), StartMonday, StartMonday.AddDays(6));

        Assert.Equal(21.32m, quote.LongRentalDiscount);
        Assert.Equal(quote.BasePrice - quote.LongRentalDiscount, quote.Total);
    }
}
