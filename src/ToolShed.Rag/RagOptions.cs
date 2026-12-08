using System.Globalization;

namespace ToolShed.Rag;

/// <summary>Ustawienia RAG ze zmiennych środowiskowych, z wartościami domyślnymi.</summary>
public sealed record RagOptions
{
    public const string GeminiBaseUrl = "https://generativelanguage.googleapis.com/v1beta/openai/";
    public const string OllamaBaseUrl = "http://localhost:11434/v1/";

    /// <summary>Adres lokalnej Ollamy (endpoint zgodny z OpenAI) albo null = Gemini.</summary>
    public string? OllamaUrl { get; init; }

    public string RepoRoot { get; init; } = "";

    /// <summary>Foldery i pliki do indeksowania, względem repozytorium. Indeksujemy tylko pliki .md.</summary>
    public string[] Sources { get; init; } = ["docs/baza-wiedzy", "docs/regulamin.md"];

    public string EmbeddingModel { get; init; } = "gemini-embedding-001";
    public string ChatModel { get; init; } = "gemini-3.8-flash";
    public int TopK { get; init; } = 20;

    /// <summary>Ilu kandydatów bierzemy z wektorów i z BM25 przed połączeniem (RRF) i obcięciem do TopK.</summary>
    public int CandidateCount { get; init; } = 30;

    /// <summary>
    /// Waga w RRF dla maili rutynowych (maile/rutynowe/): powtarzalne odpowiedzi, które wypychają dokumenty źródłowe
    /// (opisy punktów, cenniki). 1 = bez kary.
    /// </summary>
    public double RoutineMailWeight { get; init; } = 0.5;

    /// <summary>Waga w RRF dla pozostałych maili. Domyślnie 1: to one niosą pojedyncze fakty (naprawa, reklamacja, sezon).</summary>
    public double MailWeight { get; init; } = 1.0;

    /// <summary>„Dziś” na stałe (RAG_TODAY=2026-12-08), np. do testów i scenariusza; null = data systemowa.</summary>
    public DateOnly? Today { get; init; }
    public int MaxChunkChars { get; init; } = 1500;
    public int EmbeddingBatchSize { get; init; } = 20;
    public string CachePath { get; init; } = "";

    public static RagOptions FromEnvironment()
    {
        var root = FindRepoRoot(Directory.GetCurrentDirectory()) ?? FindRepoRoot(AppContext.BaseDirectory)
                   ?? throw new InvalidOperationException("Nie znalazłem katalogu repozytorium (pliku ToolShed.sln).");
        var o = new RagOptions { RepoRoot = root, CachePath = Path.Combine(root, ".rag-cache", "embeddings.json") };
        if (Env("OLLAMA_MODEL") is { } ollamaChat)
        {
            // Lokalnie przez Ollamę: OLLAMA_MODEL = model czatu, OLLAMA_EMBEDDING_MODEL = model embeddingów.
            o = o with
            {
                OllamaUrl = Env("OLLAMA_BASE_URL") ?? OllamaBaseUrl,
                ChatModel = ollamaChat,
                EmbeddingModel = Env("OLLAMA_EMBEDDING_MODEL") ?? "embeddinggemma-2:740m-nvfp4",
            };
        }

        return o with
        {
            ChatModel = o.OllamaUrl is null ? Env("GEMINI_MODEL") ?? o.ChatModel : o.ChatModel,
            EmbeddingModel = Env("RAG_EMBEDDING_MODEL") ?? o.EmbeddingModel,
            TopK = int.TryParse(Env("RAG_TOP_K"), out var k) ? k : o.TopK,
            MaxChunkChars = int.TryParse(Env("RAG_CHUNK_CHARS"), out var c) ? c : o.MaxChunkChars,
            CandidateCount = int.TryParse(Env("RAG_CANDIDATES"), out var n) ? n : o.CandidateCount,
            RoutineMailWeight = double.TryParse(Env("RAG_ROUTINE_MAIL_WEIGHT"), NumberStyles.Float, CultureInfo.InvariantCulture, out var rw) ? rw : o.RoutineMailWeight,
            MailWeight = double.TryParse(Env("RAG_MAIL_WEIGHT"), NumberStyles.Float, CultureInfo.InvariantCulture, out var mw) ? mw : o.MailWeight,
            Today = DateOnly.TryParseExact(Env("RAG_TODAY"), "yyyy-MM-dd", out var today) ? today : o.Today,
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
