using System.Text;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;

namespace ToolShed.Rag;

public sealed record SearchHit(int Rank, string Source, string Heading, double Score, string Text, string Metadata);

public sealed record AskResult(string Answer, IReadOnlyList<SearchHit> Sources, long? Tokens);

/// <summary>
/// Ścieżka zapytania: pytanie → embedding → k najbliższych fragmentów → prompt z fragmentami → odpowiedź modelu.
/// </summary>
public sealed class RagService(
    IEmbeddingGenerator<string, Embedding<float>> embeddings,
    IChatClient chat,
    VectorStoreCollection<string, KnowledgeChunk> collection,
    RagOptions options)
{
    public const string SystemPrompt =
        "Jesteś asystentem obsługi klienta wypożyczalni ToolShed. " +
        "W tym scenariuszu dziś jest 8 grudnia 2026. " +
        "Przy pytaniach o stan aktualny sprawdzaj metadane dokumentów: preferuj status obowiązujący i daty obowiązywania obejmujące dziś. " +
        "Dokumenty archiwalne i maile z wcześniejszą datą traktuj jako historyczne; nie łącz sprzecznych cen ani zasad z różnych okresów. " +
        "Odpowiadasz wyłącznie na podstawie fragmentów dokumentów podanych w wiadomości użytkownika. " +
        "Sprawdzaj wszystkie podane fragmenty, nie tylko pierwsze wyniki. Gdy pytanie łączy kilka warunków albo nie podaje lokalizacji, zestawiaj informacje z różnych fragmentów i podawaj odpowiedź warunkową, jeśli dokumenty ją uzasadniają. " +
        "Nie odmawiaj odpowiedzi, jeśli którykolwiek z fragmentów zawiera potrzebny fakt. " +
        "Po każdym zdaniu z faktem podaj numer fragmentu w nawiasie kwadratowym, np. [2]. " +
        "Jeśli fragmenty nie zawierają odpowiedzi, napisz: „Nie znalazłem tego w dokumentach.” " +
        "Odpowiadaj krótko, po polsku.";

    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string query, int? top = null, CancellationToken ct = default)
    {
        var vector = await embeddings.GenerateVectorAsync(query, cancellationToken: ct);
        var hits = new List<SearchHit>();
        await foreach (var r in collection.SearchAsync(vector, top ?? options.TopK, cancellationToken: ct))
            hits.Add(new SearchHit(hits.Count + 1, r.Record.Source, r.Record.Heading, Math.Round(r.Score ?? 0, 4), r.Record.Text, r.Record.Metadata));
        return hits;
    }

    public async Task<AskResult> AskAsync(string question, CancellationToken ct = default)
    {
        var hits = await SearchAsync(question, ct: ct);

        var user = new StringBuilder("Fragmenty dokumentów:\n\n");
        foreach (var h in hits)
            user.Append($"[{h.Rank}] (źródło: {h.Source}; metadane: {h.Metadata})\n{h.Text}\n\n");
        user.Append($"Pytanie: {question}");

        var response = await KnowledgeIngestor.WithRetryAsync(() => chat.GetResponseAsync(
            [new ChatMessage(ChatRole.System, SystemPrompt), new ChatMessage(ChatRole.User, user.ToString())],
            cancellationToken: ct), ct);

        return new AskResult(response.Text, hits, response.Usage?.TotalTokenCount);
    }
}
