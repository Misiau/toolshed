using System.Text.RegularExpressions;

namespace ToolShed.Rag;

/// <summary>
/// Indeks słów kluczowych (BM25) nad tymi samymi fragmentami co indeks wektorowy.
/// Uzupełnia wektory tam, gdzie liczy się dokładne słowo: kody (RENT-70), skróty, nazwy miast, „zaległy zwrot”.
/// Polska odmiana: słowa przycinamy do 5 liter („soboty”, „sobotę” → „sobot”), bez prawdziwego stemmera.
/// </summary>
public sealed partial class KeywordIndex
{
    private const double K1 = 1.2;
    private const double B = 0.75;
    private const int PrefixLength = 5;

    private static readonly HashSet<string> StopWords =
    [
        "ile", "czy", "jak", "jaki", "jaka", "jakie", "jest", "się", "nie", "czym", "gdzie", "kto", "kiedy", "tak",
        "oraz", "albo", "lub", "przy", "jeśli", "może", "mogę", "przez", "który", "która", "które", "też", "dla", "jej",
        "jego", "ten", "tej", "tym", "ich", "pan", "pani", "dzień", "dobry",
    ];

    private sealed record Doc(KnowledgeChunk Chunk, Dictionary<string, int> Tf, int Length);
    private sealed record Snapshot(List<Doc> Docs, Dictionary<string, int> Df, double AvgLength);

    private volatile Snapshot _snapshot = new([], new(), 0);

    public int Count => _snapshot.Docs.Count;

    public void Build(IEnumerable<KnowledgeChunk> chunks)
    {
        var docs = new List<Doc>();
        var df = new Dictionary<string, int>();
        foreach (var c in chunks)
        {
            var tokens = Tokenize(c.Text).ToList();
            var tf = tokens.GroupBy(t => t).ToDictionary(g => g.Key, g => g.Count());
            foreach (var term in tf.Keys) df[term] = df.GetValueOrDefault(term) + 1;
            docs.Add(new Doc(c, tf, tokens.Count));
        }
        _snapshot = new Snapshot(docs, df, docs.Count == 0 ? 0 : docs.Average(d => d.Length));
    }

    public IReadOnlyList<(KnowledgeChunk Chunk, double Score)> Search(string query, int top, Func<KnowledgeChunk, bool>? filter = null)
    {
        var s = _snapshot;
        var terms = Tokenize(query).Distinct().Where(s.Df.ContainsKey).ToList();
        if (terms.Count == 0) return [];

        var n = s.Docs.Count;
        var results = new List<(KnowledgeChunk, double)>();
        foreach (var d in s.Docs)
        {
            if (filter != null && !filter(d.Chunk)) continue;
            double score = 0;
            foreach (var t in terms)
            {
                if (!d.Tf.TryGetValue(t, out var f)) continue;
                var idf = Math.Log(1 + (n - s.Df[t] + 0.5) / (s.Df[t] + 0.5));
                score += idf * f * (K1 + 1) / (f + K1 * (1 - B + B * d.Length / s.AvgLength));
            }
            if (score > 0) results.Add((d.Chunk, score));
        }
        return results.OrderByDescending(r => r.Item2).Take(top).ToList();
    }

    /// <summary>Małe litery, słowa od 3 liter przycięte do 5 znaków, liczby w całości (RENT-70 → „rent”, „70”).</summary>
    public static IEnumerable<string> Tokenize(string text)
    {
        foreach (Match m in Token().Matches(text.ToLowerInvariant()))
        {
            var t = m.Value;
            if (char.IsDigit(t[0])) { yield return t; continue; }
            if (t.Length < 3 || StopWords.Contains(t)) continue;
            yield return t.Length > PrefixLength ? t[..PrefixLength] : t;
        }
    }

    [GeneratedRegex(@"\p{L}+|\d+")]
    private static partial Regex Token();
}
