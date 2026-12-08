using System.Text.RegularExpressions;

namespace ToolShed.Rag;

public static class HybridSearch
{
    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "czy", "co", "jak", "jaki", "jaka", "jakie", "ile", "jest", "są", "za", "do", "w", "we", "na", "i", "z", "o", "się", "mi", "to", "gdzie",
    };

    private static readonly string[] ScenarioMonthNames =
    [
        "styczniu", "lutym", "marcu", "kwietniu", "maju", "czerwcu",
        "lipcu", "sierpniu", "wrześniu", "październiku", "listopadzie", "grudniu",
    ];

    public static bool ShouldFuseKeywords(string query)
    {
        if (Regex.IsMatch(query, @"\bRENT-\d+\b", RegexOptions.IgnoreCase) ||
            Regex.IsMatch(query, @"\b[A-Z]{2,5}\b")) return true;

        var terms = Terms(query).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return terms.Contains("park") && terms.Contains("przyczep");
    }

    public static IReadOnlyList<string> Rank(string query, IEnumerable<string> vectorRanked, IEnumerable<string> keywordRanked) =>
        ShouldFuseKeywords(query)
            ? ReciprocalRankFusion(vectorRanked, keywordRanked)
            : vectorRanked.Distinct(StringComparer.Ordinal).ToList();

    public static string AddScenarioDate(string query, DateOnly asOfDate)
    {
        var asksCurrentHours = Regex.IsMatch(query, @"do której|godzin|czynny|otwar", RegexOptions.IgnoreCase);
        var hasExplicitDate = Regex.IsMatch(query,
            @"\b(stycz\w*|lut\w*|mar\w*|kwiet\w*|maj\w*|czer\w*|lip\w*|sierp\w*|wrze\w*|paźdz\w*|listop\w*|grudz\w*|20\d{2})\b",
            RegexOptions.IgnoreCase);
        return asksCurrentHours && !hasExplicitDate
            ? $"{query} w {ScenarioMonthNames[asOfDate.Month - 1]} {asOfDate.Year}"
            : query;
    }

    public static IReadOnlyList<KnowledgeChunk> KeywordRank(string query, IEnumerable<KnowledgeChunk> chunks)
    {
        var terms = Terms(query).Where(term => !StopWords.Contains(term)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (terms.Length == 0) return [];

        return chunks.Select(chunk =>
            {
                var textTerms = Terms($"{chunk.Title} {chunk.Heading} {chunk.Metadata} {chunk.Text}")
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                var matched = terms.Count(textTerms.Contains);
                return (Chunk: chunk, Matched: matched, Rate: (double)matched / terms.Length);
            })
            .Where(item => item.Matched > 0)
            .OrderByDescending(item => item.Rate)
            .ThenByDescending(item => item.Matched)
            .ThenBy(item => item.Chunk.Id, StringComparer.Ordinal)
            .Select(item => item.Chunk)
            .ToList();
    }

    public static IReadOnlyList<string> ReciprocalRankFusion(IEnumerable<string> vectorRanked, IEnumerable<string> keywordRanked, int rrfK = 60)
    {
        var scores = new Dictionary<string, double>(StringComparer.Ordinal);
        AddRanks(vectorRanked, scores, rrfK);
        AddRanks(keywordRanked, scores, rrfK);
        return scores.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => pair.Key).ToList();
    }

    private static void AddRanks(IEnumerable<string> ids, Dictionary<string, double> scores, int rrfK)
    {
        var rank = 0;
        foreach (var id in ids.Distinct(StringComparer.Ordinal))
        {
            rank++;
            scores[id] = scores.GetValueOrDefault(id) + 1d / (rrfK + rank);
        }
    }

    private static IEnumerable<string> Terms(string text) =>
        Regex.Matches(text.ToLowerInvariant(), @"[\p{L}\p{N}]+(?:-[\p{L}\p{N}]+)*")
            .Select(match => NormalizeTerm(match.Value));

    private static string NormalizeTerm(string term)
    {
        if (term.StartsWith("zapark", StringComparison.Ordinal) || term == "parking" || term.StartsWith("parku", StringComparison.Ordinal))
            return "park";
        if (term.StartsWith("przyczep", StringComparison.Ordinal)) return "przyczep";
        if (term.StartsWith("sobot", StringComparison.Ordinal) || term == "sob") return "sobota";
        return term;
    }
}
