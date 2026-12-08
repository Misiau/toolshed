using System.ClientModel;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using Microsoft.SemanticKernel.Connectors.InMemory;
using OpenAI;
using ToolShed.Rag;

namespace ToolShed.Mcp;

/// <summary>
/// Wyszukiwanie w bazie wiedzy dla narzędzia search_knowledge.
/// Z kluczem GEMINI_API_KEY: RAG z S05 (embeddingi, pamięć w .rag-cache/).
/// Bez klucza albo gdy Gemini nie odpowiada: proste wyszukiwanie po słowach kluczowych, żeby serwer zawsze działał.
/// </summary>
public sealed class KnowledgeSearch
{
    private readonly RagOptions _options;
    private readonly KnowledgeIngestor? _ingestor;
    private readonly RagService? _rag;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private bool _ingested;
    private List<KnowledgeChunk>? _chunks;

    public KnowledgeSearch(RagOptions options)
    {
        _options = options;
        var key = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (string.IsNullOrWhiteSpace(key)) return;

        var client = new OpenAIClient(new ApiKeyCredential(key), new OpenAIClientOptions { Endpoint = new Uri(RagOptions.GeminiBaseUrl) });
        var embeddings = client.GetEmbeddingClient(options.EmbeddingModel).AsIEmbeddingGenerator();
        var collection = new InMemoryVectorStore().GetCollection<string, KnowledgeChunk>("baza-wiedzy");
        _ingestor = new KnowledgeIngestor(embeddings, collection, new EmbeddingCache(options.CachePath), options);
        // Model czatu nie jest tu potrzebny: odpowiedź składa model harnessu, serwer tylko szuka.
        _rag = new RagService(embeddings, new NoChatClient(), collection, options);
    }

    public string Mode => _rag is null ? "słowa kluczowe (brak GEMINI_API_KEY)" : "embeddingi (RAG z S05)";

    public async Task<string> WarmUpAsync(CancellationToken ct = default)
    {
        if (_ingestor is null) return "Brak GEMINI_API_KEY: serwer użyje wyszukiwania po słowach kluczowych.";
        var r = await _ingestor.IngestAsync(ct);
        _ingested = true;
        return $"Indeks gotowy: {r.Files} plików, {r.Chunks} fragmentów, nowych embeddingów: {r.NewEmbeddings}.";
    }

    public async Task<(IReadOnlyList<SearchHit> Hits, string Mode)> SearchAsync(string query, int top, CancellationToken ct = default)
    {
        if (_rag is not null)
        {
            try
            {
                await _lock.WaitAsync(ct);
                try { if (!_ingested) await WarmUpAsync(ct); }
                finally { _lock.Release(); }
                return (await _rag.SearchAsync(query, top, ct), Mode);
            }
            catch (ClientResultException ex)
            {
                return (KeywordSearch(query, top), $"słowa kluczowe (Gemini zwrócił {ex.Status})");
            }
        }
        return (KeywordSearch(query, top), Mode);
    }

    /// <summary>Zapasowe wyszukiwanie: ile słów z pytania (pierwsze 5 liter) występuje we fragmencie.</summary>
    internal IReadOnlyList<SearchHit> KeywordSearch(string query, int top)
    {
        _chunks ??= LoadChunks();
        var terms = Words(query).Select(Stem).Distinct().ToList();
        return _chunks
            .Select(c => (Chunk: c, Score: (double)Words(c.Text).Select(Stem).Distinct().Count(terms.Contains) / Math.Max(terms.Count, 1)))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .Take(top)
            .Select((x, i) => new SearchHit(i + 1, x.Chunk.Source, x.Chunk.Heading, Math.Round(x.Score, 4), x.Chunk.Text))
            .ToList();
    }

    private List<KnowledgeChunk> LoadChunks()
    {
        var chunks = new List<KnowledgeChunk>();
        foreach (var s in _options.Sources)
        {
            var path = Path.Combine(_options.RepoRoot, s);
            var files = File.Exists(path) ? [path]
                : Directory.Exists(path) ? Directory.EnumerateFiles(path, "*.md", SearchOption.AllDirectories).Order().ToArray()
                : Array.Empty<string>();
            foreach (var f in files)
                chunks.AddRange(MarkdownChunker.Chunk(Path.GetRelativePath(_options.RepoRoot, f).Replace('\\', '/'), File.ReadAllText(f), _options.MaxChunkChars));
        }
        return chunks;
    }

    private static IEnumerable<string> Words(string text) =>
        Regex.Matches(text.ToLowerInvariant(), @"[\p{L}\p{N}-]{3,}").Select(m => m.Value);

    private static string Stem(string word) => word.Length > 5 ? word[..5] : word;

    private sealed class NoChatClient : IChatClient
    {
        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException("Serwer MCP tylko wyszukuje; odpowiada model harnessu.");
        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public object? GetService(Type serviceType, object? serviceKey = null) => null;
        public void Dispose() { }
    }
}
