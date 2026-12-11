namespace ToolShed.Rag;

/// <summary>Ustawienia RAG ze zmiennych środowiskowych, z wartościami domyślnymi.</summary>
public sealed record RagOptions
{
    public const string GeminiBaseUrl = "https://generativelanguage.googleapis.com/v1beta/openai/";

    public string RepoRoot { get; init; } = "";

    /// <summary>Foldery i pliki do indeksowania, względem repozytorium. Indeksujemy tylko pliki .md.</summary>
    public string[] Sources { get; init; } = ["docs/baza-wiedzy", "docs/regulamin.md"];

    public string EmbeddingModel { get; init; } = "gemini-embedding-001";
    public string ChatModel { get; init; } = "gemini-3.8-flash";
    public int TopK { get; init; } = 5;
    public int MaxChunkChars { get; init; } = 1500;
    public int EmbeddingBatchSize { get; init; } = 20;
    public string CachePath { get; init; } = "";
    public DateOnly AsOfDate { get; init; } = new(2026, 12, 8);

    public static RagOptions FromEnvironment()
    {
        var root = FindRepoRoot(Directory.GetCurrentDirectory()) ?? FindRepoRoot(AppContext.BaseDirectory)
                   ?? throw new InvalidOperationException("Nie znalazłem katalogu repozytorium (pliku ToolShed.sln).");
        var o = new RagOptions { RepoRoot = root, CachePath = Path.Combine(root, ".rag-cache", "embeddings.json") };
        return o with
        {
            ChatModel = Env("GEMINI_MODEL") ?? o.ChatModel,
            EmbeddingModel = Env("RAG_EMBEDDING_MODEL") ?? o.EmbeddingModel,
            TopK = int.TryParse(Env("RAG_TOP_K"), out var k) ? k : o.TopK,
            MaxChunkChars = int.TryParse(Env("RAG_CHUNK_CHARS"), out var c) ? c : o.MaxChunkChars,
            AsOfDate = DateOnly.TryParseExact(Env("RAG_AS_OF_DATE"), "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var date) ? date : o.AsOfDate,
        };
    }

    public static string? FindRepoRoot(string start)
    {
        for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "ToolShed.sln"))) return d.FullName;
        return null;
    }

    private static string? Env(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } v ? v : null;
}
