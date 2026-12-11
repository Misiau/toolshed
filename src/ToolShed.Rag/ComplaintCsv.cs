using System.Globalization;
using System.Text.RegularExpressions;

namespace ToolShed.Rag;

public static partial class ComplaintCsv
{
    private static readonly Dictionary<string, (int Number, string InMonth)> Months = new(StringComparer.OrdinalIgnoreCase)
    {
        ["styczniu"] = (1, "styczniu"), ["lutym"] = (2, "lutym"), ["marcu"] = (3, "marcu"),
        ["kwietniu"] = (4, "kwietniu"), ["maju"] = (5, "maju"), ["czerwcu"] = (6, "czerwcu"),
        ["lipcu"] = (7, "lipcu"), ["sierpniu"] = (8, "sierpniu"), ["wrześniu"] = (9, "wrześniu"),
        ["październiku"] = (10, "październiku"), ["listopadzie"] = (11, "listopadzie"), ["grudniu"] = (12, "grudniu"),
    };

    public static AskResult? TryAnswer(string question, string repoRoot)
    {
        if (!question.Contains("reklamac", StringComparison.OrdinalIgnoreCase) ||
            !Regex.IsMatch(question, @"\bile\b", RegexOptions.IgnoreCase)) return null;

        var match = MonthPattern().Match(question);
        if (!match.Success || !Months.TryGetValue(match.Groups[1].Value, out var month) || match.Groups[2].Value != "2026")
            return null;

        const string source = "docs/baza-wiedzy/dane/reklamacje-2026.csv";
        var path = Path.Combine(repoRoot, source.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(path)) return null;

        var count = File.ReadLines(path).Skip(1).Count(line =>
        {
            var dateText = line.Split(';', 2)[0];
            return DateOnly.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                   && date.Year == 2026 && date.Month == month.Number;
        });
        var evidence = new SearchHit(1, source, "", 1, $"Wiersze CSV z datą w {month.InMonth} 2026: {count}.");
        return new AskResult($"W {month.InMonth} 2026 odnotowano {count} {ComplaintNoun(count)} [1].", [evidence], null);
    }

    private static string ComplaintNoun(int count) => count % 10 == 1 && count % 100 != 11
        ? "reklamację"
        : count % 10 is >= 2 and <= 4 && count % 100 is not (>= 12 and <= 14)
            ? "reklamacje"
            : "reklamacji";

    [GeneratedRegex(@"\b(?:w|we)\s+(styczniu|lutym|marcu|kwietniu|maju|czerwcu|lipcu|sierpniu|wrześniu|październiku|listopadzie|grudniu)\s+(20\d{2})\b", RegexOptions.IgnoreCase)]
    private static partial Regex MonthPattern();
}
