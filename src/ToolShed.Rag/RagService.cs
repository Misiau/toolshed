using System.Text;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;

namespace ToolShed.Rag;

public sealed record SearchHit(int Rank, string Source, string Heading, double Score, string Text, string Metadata = "");

public sealed record AskResult(string Answer, IReadOnlyList<SearchHit> Sources, long? Tokens);

/// <summary>
/// Ścieżka zapytania: pytanie → embedding → k najbliższych fragmentów → prompt z fragmentami → odpowiedź modelu.
/// </summary>
public sealed class RagService(
    IEmbeddingGenerator<string, Embedding<float>> embeddings,
    IChatClient chat,
    VectorStoreCollection<string, KnowledgeChunk> collection,
    RagOptions options,
    KnowledgeIngestor? ingestor = null)
{
    public const string SystemPrompt =
        "Jesteś asystentem obsługi klienta wypożyczalni ToolShed. " +
        "Odpowiadasz wyłącznie na podstawie fragmentów dokumentów podanych w wiadomości użytkownika. " +
        "Po każdym zdaniu z faktem podaj numer fragmentu w nawiasie kwadratowym, np. [2]. " +
        "Obowiązująca data scenariusza jest podana w kontekście. Uwzględniaj tylko źródła obowiązujące w tej dacie; preferuj aktualny regulamin i cennik nad archiwalnymi aneksami i starszymi mailami. " +
        "Gdy fragmenty zawierają dane potrzebne do obliczenia, zastosuj wszystkie podane reguły i policz wynik. " +
        "Jeśli fragmenty nie zawierają odpowiedzi, napisz: „Nie znalazłem tego w dokumentach.” " +
        "Odpowiadaj krótko, po polsku.";

    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string query, int? top = null, CancellationToken ct = default)
    {
        var searchQuery = HybridSearch.AddScenarioDate(query, options.AsOfDate);
        var vector = await embeddings.GenerateVectorAsync(searchQuery, cancellationToken: ct);
        var limit = top ?? options.TopK;
        var candidateLimit = Math.Max(limit * 4, 20);
        var vectorCandidates = new List<(KnowledgeChunk Chunk, double Score)>();
        await foreach (var r in collection.SearchAsync(vector, candidateLimit, cancellationToken: ct))
            if (SourceValidity.IsValid(r.Record.Metadata, options.AsOfDate))
                vectorCandidates.Add((r.Record, Math.Round(r.Score ?? 0, 4)));

        var allChunks = ingestor?.IndexedChunks ?? vectorCandidates.Select(hit => hit.Chunk).ToList();
        var keywordCandidates = HybridSearch.KeywordRank(query, allChunks
            .Where(chunk => SourceValidity.IsValid(chunk.Metadata, options.AsOfDate)))
            .Take(candidateLimit).ToList();
        var byId = vectorCandidates.Concat(keywordCandidates.Select(chunk => (Chunk: chunk, Score: 0d)))
            .GroupBy(item => item.Chunk.Id, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First().Chunk, StringComparer.Ordinal);
        var vectorScores = vectorCandidates.ToDictionary(item => item.Chunk.Id, item => item.Score, StringComparer.Ordinal);
        var ranks = HybridSearch.Rank(query, vectorCandidates.Select(item => item.Chunk.Id), keywordCandidates.Select(chunk => chunk.Id));
        var hits = new List<SearchHit>();
        var seenContent = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in ranks)
        {
            var chunk = byId[id];
            var fingerprint = string.Join(' ', chunk.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
            if (!seenContent.Add(fingerprint)) continue;
            hits.Add(new SearchHit(hits.Count + 1, chunk.Source, chunk.Heading, vectorScores.GetValueOrDefault(id), chunk.Text, chunk.Metadata));
            if (hits.Count == limit) break;
        }
        return hits;
    }

    public async Task<AskResult> AskAsync(string question, CancellationToken ct = default)
    {
        var csvAnswer = ComplaintCsv.TryAnswer(question, options.RepoRoot);
        if (csvAnswer is not null) return csvAnswer;

        var hits = await SearchAsync(question, ct: ct);

        var user = new StringBuilder($"Data scenariusza: {options.AsOfDate:yyyy-MM-dd}. Fragmenty dokumentów:\n\n");
        foreach (var h in hits)
            user.Append($"[{h.Rank}] (źródło: {h.Source}; metadane: {h.Metadata})\n{h.Text}\n\n");
        user.Append($"Pytanie: {question}");

        var response = await KnowledgeIngestor.WithRetryAsync(() => chat.GetResponseAsync(
            [new ChatMessage(ChatRole.System, SystemPrompt), new ChatMessage(ChatRole.User, user.ToString())],
            cancellationToken: ct), ct);

        return new AskResult(response.Text, hits, response.Usage?.TotalTokenCount);
    }
}
