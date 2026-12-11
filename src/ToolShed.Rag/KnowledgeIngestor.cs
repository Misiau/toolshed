using System.ClientModel;
using System.Diagnostics;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;

namespace ToolShed.Rag;

public sealed record IngestResult(int Files, int Chunks, int NewEmbeddings, long ElapsedMs);

/// <summary>
/// Ścieżka indeksowania: pliki .md → fragmenty → embeddingi (z pamięcią na dysku) → zapis w kolekcji wektorów.
/// </summary>
public sealed class KnowledgeIngestor(
    IEmbeddingGenerator<string, Embedding<float>> embeddings,
    VectorStoreCollection<string, KnowledgeChunk> collection,
    EmbeddingCache cache,
    RagOptions options)
{
    public IReadOnlyList<KnowledgeChunk> IndexedChunks { get; private set; } = [];

    public async Task<IngestResult> IngestAsync(CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var files = FindFiles().ToList();

        var chunks = new List<KnowledgeChunk>();
        foreach (var file in files)
        {
            var source = Path.GetRelativePath(options.RepoRoot, file).Replace('\\', '/');
            chunks.AddRange(MarkdownChunker.Chunk(source, await File.ReadAllTextAsync(file, ct), options.MaxChunkChars));
        }
        IndexedChunks = chunks;

        // Embeddingi liczymy tylko dla fragmentów, których nie ma w pamięci (nowe albo zmienione).
        var missing = chunks.Where(c => !cache.TryGet(EmbeddingCache.Key(options.EmbeddingModel, c.Text), out _)).ToList();
        foreach (var batch in missing.Chunk(options.EmbeddingBatchSize))
        {
            var vectors = await WithRetryAsync(() => embeddings.GenerateAsync(batch.Select(c => c.Text), cancellationToken: ct), ct);
            for (var i = 0; i < batch.Length; i++)
                cache.Set(EmbeddingCache.Key(options.EmbeddingModel, batch[i].Text), vectors[i].Vector.ToArray());
            cache.Save();
            Console.Error.WriteLine($"  embeddingi: {Math.Min(missing.IndexOf(batch[^1]) + 1, missing.Count)}/{missing.Count}");
        }

        foreach (var c in chunks)
        {
            cache.TryGet(EmbeddingCache.Key(options.EmbeddingModel, c.Text), out var v);
            c.Vector = v;
        }

        await collection.EnsureCollectionExistsAsync(ct);
        await collection.UpsertAsync(chunks, ct);
        return new IngestResult(files.Count, chunks.Count, missing.Count, sw.ElapsedMilliseconds);
    }

    private IEnumerable<string> FindFiles()
    {
        foreach (var s in options.Sources)
        {
            var path = Path.Combine(options.RepoRoot, s);
            if (File.Exists(path)) yield return path;
            else if (Directory.Exists(path))
                foreach (var f in Directory.EnumerateFiles(path, "*.md", SearchOption.AllDirectories).Order())
                    yield return f;
        }
    }

    /// <summary>Darmowy plan Gemini ma limity na minutę (429), a serwer bywa przeciążony (503): czekamy i próbujemy ponownie.</summary>
    internal static async Task<T> WithRetryAsync<T>(Func<Task<T>> call, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            try { return await call(); }
            catch (ClientResultException ex) when (ex.Status is 429 or 503 && attempt < 6)
            {
                var wait = TimeSpan.FromSeconds(15 * attempt);
                Console.Error.WriteLine($"  serwer Gemini zajęty ({ex.Status}), czekam {wait.TotalSeconds} s…");
                await Task.Delay(wait, ct);
            }
        }
    }
}
