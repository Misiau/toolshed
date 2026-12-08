using System.Globalization;
using System.Text;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;

namespace ToolShed.Rag;

public sealed record SearchHit(int Rank, string Source, string Heading, double Score, string Text, string Metadata = "");

public sealed record AskResult(string Answer, IReadOnlyList<SearchHit> Sources, long? Tokens);

/// <summary>
/// Ścieżka zapytania: pytanie → kandydaci z wektorów i z BM25 (tylko dokumenty obowiązujące dziś)
/// → połączenie przez RRF → bez duplikatów → k fragmentów → prompt z fragmentami, metadanymi i dzisiejszą datą → odpowiedź.
/// </summary>
public sealed class RagService(
    IEmbeddingGenerator<string, Embedding<float>> embeddings,
    IChatClient chat,
    VectorStoreCollection<string, KnowledgeChunk> collection,
    RagOptions options,
    KeywordIndex? keywords = null,
    ComplaintsTool? complaints = null,
    PriceTool? prices = null)
{
    /// <summary>Stała z Reciprocal Rank Fusion: 1/(60 + pozycja). Wygładza różnice między pierwszymi miejscami.</summary>
    private const int RrfK = 60;

    /// <summary>Ile razy więcej wyników pobieramy z każdego wyszukiwania, żeby po usunięciu duplikatów zostało CandidateCount.</summary>
    private const int DuplicateReserve = 4;

    public const string SystemPrompt =
        "Jesteś asystentem obsługi klienta wypożyczalni ToolShed. " +
        "Odpowiadasz wyłącznie na podstawie fragmentów dokumentów podanych w wiadomości użytkownika. " +
        "Po każdym zdaniu z faktem podaj numer fragmentu w nawiasie kwadratowym, np. [2]. " +
        "Jeśli fragmenty nie zawierają odpowiedzi, napisz: „Nie znalazłem tego w dokumentach.” " +
        "Odpowiadaj krótko, po polsku.";

    public DateOnly Today => options.Today ?? DateOnly.FromDateTime(DateTime.Now);

    public string BuildSystemPrompt()
    {
        var pl = CultureInfo.GetCultureInfo("pl-PL");
        var sb = new StringBuilder(SystemPrompt);
        sb.Append($" Dziś jest {Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} ({Today.ToString("dddd, d MMMM yyyy", pl)}). ");
        sb.Append("Odpowiedź ma być aktualna na dziś: uwzględnij bieżący miesiąc, dzień tygodnia i sezon " +
                  "(np. godziny otwarcia w danym miesiącu, dostępność sprzętu zimą). ");
        sb.Append("Przy każdym fragmencie są metadane (typ dokumentu i daty). Gdy fragmenty są sprzeczne, wybierz informację " +
                  "obowiązującą dziś: cennik, regulamin i procedura mają pierwszeństwo przed mailem, nowszy dokument przed starszym. " +
                  "Podaj jedną konkretną odpowiedź; starszą wartość możesz najwyżej wspomnieć jako nieaktualną. ");
        if (prices != null)
            sb.Append($"Gdy pytanie dotyczy kwoty za wypożyczenie na konkretne dni, nie licz sam: użyj narzędzia {PriceTool.Name} " +
                      "(daty RRRR-MM-DD; dla „od soboty do niedzieli” podaj najbliższą przyszłą sobotę i niedzielę w pytanym miesiącu) " +
                      $"i powołaj się na [{PriceTool.PriceListFolder}]. Dostępność sprzętu (np. sezon) sprawdź osobno we fragmentach. ");
        else
            sb.Append("Gdy pytanie wymaga obliczenia (np. ceny za kilka dni z rabatami), policz je z reguł we fragmentach i pokaż wynik. ");
        if (complaints != null)
            sb.Append($"Do pytań o liczbę albo zestawienie reklamacji użyj narzędzia {ComplaintsTool.Name} i powołaj się na [{ComplaintsTool.RelativePath}].");
        return sb.ToString();
    }

    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string query, int? top = null, CancellationToken ct = default)
    {
        var k = top ?? options.TopK;
        var candidates = Math.Max(k, options.CandidateCount);
        var today = Today;
        bool Current(KnowledgeChunk c) => DocumentValidity.IsCurrent(c.Metadata, today);

        // Pobieramy z zapasem i usuwamy powtórzone odpowiedzi PRZED obcięciem do puli kandydatów: inaczej
        // kilkanaście identycznych maili rutynowych zajmuje całą pulę i np. wiersz cennika w ogóle do niej nie trafia.
        var pool = candidates * DuplicateReserve;
        var vector = await embeddings.GenerateVectorAsync(query, cancellationToken: ct);
        var rawVector = new List<(KnowledgeChunk Chunk, double Score)>();
        await foreach (var r in collection.SearchAsync(vector, pool, cancellationToken: ct))
            if (Current(r.Record)) rawVector.Add((r.Record, r.Score ?? 0));
        var vectorHits = Distinct(rawVector, candidates);

        var keywordHits = keywords is null ? [] : Distinct(keywords.Search(query, pool, Current), candidates);

        // Bez indeksu słów: kolejność i wynik z wektorów. Z indeksem: Reciprocal Rank Fusion obu list z wagą źródła.
        IEnumerable<(KnowledgeChunk Chunk, double Score)> ranked = keywordHits.Count > 0
            ? Fuse([vectorHits, keywordHits], c => SourceWeight(c, options))
            : vectorHits;

        // Maile rutynowe powtarzają tę samą odpowiedź: zostaje jeden fragment z danym tekstem odpowiedzi.
        var seen = new HashSet<string>();
        var hits = new List<SearchHit>();
        foreach (var (c, score) in ranked)
        {
            if (!seen.Add(MailCleaner.ReplyKey(c.Text))) continue;
            hits.Add(new SearchHit(hits.Count + 1, c.Source, c.Heading, Math.Round(score, 4), c.Text, DocumentValidity.ForPrompt(c.Metadata)));
            if (hits.Count == k) break;
        }
        return hits;
    }

    /// <summary>
    /// Reciprocal Rank Fusion: fragment dostaje waga × Σ 1/(60 + pozycja) z każdej listy, w której wystąpił.
    /// Waga &lt; 1 obniża cały typ źródła, ale fragment z pierwszych miejsc obu list nadal może wygrać.
    /// </summary>
    public static List<(KnowledgeChunk Chunk, double Score)> Fuse(
        IEnumerable<IReadOnlyList<(KnowledgeChunk Chunk, double Score)>> lists, Func<KnowledgeChunk, double> weight)
    {
        var fused = new Dictionary<string, (KnowledgeChunk Chunk, double Score)>();
        foreach (var list in lists)
            for (var i = 0; i < list.Count; i++)
            {
                var c = list[i].Chunk;
                var prev = fused.GetValueOrDefault(c.Id, (c, 0));
                fused[c.Id] = (c, prev.Score + 1.0 / (RrfK + i + 1));
            }
        return fused.Values
            .Select(f => (f.Chunk, f.Score * weight(f.Chunk)))
            .OrderByDescending(f => f.Item2)
            .ThenByDescending(f => f.Chunk.Source, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Jedna lista kandydatów bez powtórzonych odpowiedzi (MailCleaner.ReplyKey), najwyżej <paramref name="take"/> pozycji.
    /// Przy równym wyniku wygrywa nowszy plik (ścieżki maili zaczynają się od daty), więc kolejność jest stała.
    /// </summary>
    public static List<(KnowledgeChunk Chunk, double Score)> Distinct(
        IEnumerable<(KnowledgeChunk Chunk, double Score)> hits, int take)
    {
        var seen = new HashSet<string>();
        return hits
            .OrderByDescending(h => h.Score)
            .ThenByDescending(h => h.Chunk.Source, StringComparer.Ordinal)
            .Where(h => seen.Add(MailCleaner.ReplyKey(h.Chunk.Text)))
            .Take(take)
            .ToList();
    }

    /// <summary>Waga źródła w RRF: maile rutynowe i pozostałe maile według ustawień, reszta dokumentów 1.</summary>
    public static double SourceWeight(KnowledgeChunk c, RagOptions o) =>
        c.Type != "mail" ? 1.0
        : c.Source.Contains("/rutynowe/", StringComparison.Ordinal) ? o.RoutineMailWeight
        : o.MailWeight;

    public async Task<AskResult> AskAsync(string question, CancellationToken ct = default)
    {
        var hits = await SearchAsync(question, ct: ct);

        var user = new StringBuilder("Fragmenty dokumentów:\n\n");
        foreach (var h in hits)
        {
            var meta = h.Metadata.Length > 0 ? $"; {h.Metadata}" : "";
            user.Append($"[{h.Rank}] (źródło: {h.Source}{meta})\n{h.Text}\n\n");
        }
        user.Append($"Pytanie: {question}");

        var tools = new List<AITool>();
        if (complaints != null) tools.Add(complaints.AsAIFunction());
        if (prices != null) tools.Add(prices.AsAIFunction());
        var chatOptions = tools.Count > 0 ? new ChatOptions { Tools = tools } : null;
        var response = await chat.GetResponseAsync(
            [new ChatMessage(ChatRole.System, BuildSystemPrompt()), new ChatMessage(ChatRole.User, user.ToString())],
            chatOptions, cancellationToken: ct);

        return new AskResult(response.Text, hits, response.Usage?.TotalTokenCount);
    }
}
