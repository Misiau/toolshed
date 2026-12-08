// ToolShed.Rag: proste API z RAG nad bazą wiedzy ToolShed (docs/baza-wiedzy + docs/regulamin.md).
// Start: $env:GEMINI_API_KEY = "<klucz>"; dotnet run --project src/ToolShed.Rag
// Lokalnie (Ollama): OLLAMA_MODEL=gemma4:26b-mlx [OLLAMA_EMBEDDING_MODEL=embeddinggemma-2:740m-nvfp4] dotnet run --project src/ToolShed.Rag
// Przy starcie indeksuje dokumenty (embeddingi trafiają do .rag-cache/, drugi start jest szybki), potem:
//   GET  http://localhost:5090/search?q=olej do kosiarki      → fragmenty i podobieństwo
//   GET  http://localhost:5090/ask?q=Ile kosztuje kosiarka?    → odpowiedź modelu ze źródłami
//   POST http://localhost:5090/ingest                          → ponowne indeksowanie po zmianie dokumentów
using System.ClientModel;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;
using Microsoft.SemanticKernel.Connectors.InMemory;
using OpenAI;
using ToolShed.Rag;

var options = RagOptions.FromEnvironment();
OpenAIClient openAi;
if (options.OllamaUrl is { } ollamaUrl)
{
    // Lokalna Ollama: klucz jest ignorowany, modele lokalne odpowiadają wolniej, więc dłuższy limit czasu.
    openAi = new OpenAIClient(new ApiKeyCredential("ollama"),
        new OpenAIClientOptions { Endpoint = new Uri(ollamaUrl), NetworkTimeout = TimeSpan.FromMinutes(10) });
}
else
{
    var apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
    if (string.IsNullOrWhiteSpace(apiKey))
    {
        Console.Error.WriteLine("Brak zmiennej środowiskowej GEMINI_API_KEY (albo OLLAMA_MODEL dla lokalnej Ollamy). Ustaw ją w tym terminalu: $env:GEMINI_API_KEY = \"<klucz>\"");
        return 1;
    }

    openAi = new OpenAIClient(new ApiKeyCredential(apiKey), new OpenAIClientOptions { Endpoint = new Uri(RagOptions.GeminiBaseUrl) });
}

var builder = WebApplication.CreateBuilder(args);
if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
    builder.WebHost.UseUrls("http://localhost:5090");

builder.Services.AddSingleton(options);
builder.Services.AddSingleton(openAi.GetEmbeddingClient(options.EmbeddingModel).AsIEmbeddingGenerator());
// UseFunctionInvocation: gdy model poprosi o narzędzie (policz_reklamacje), klient sam je wywoła i odeśle wynik.
builder.Services.AddSingleton(openAi.GetChatClient(options.ChatModel).AsIChatClient().AsBuilder().UseFunctionInvocation().Build());
// Magazyn wektorów w pamięci procesu. Zamiana na Qdrant, pgvector albo Azure AI Search = inny konektor tutaj.
builder.Services.AddSingleton<VectorStoreCollection<string, KnowledgeChunk>>(
    new InMemoryVectorStore().GetCollection<string, KnowledgeChunk>("baza-wiedzy"));
builder.Services.AddSingleton(new EmbeddingCache(options.CachePath));
builder.Services.AddSingleton<KeywordIndex>();
builder.Services.AddSingleton<ComplaintsTool>();
builder.Services.AddSingleton<PriceTool>();
builder.Services.AddSingleton<KnowledgeIngestor>();
builder.Services.AddSingleton<RagService>();

var app = builder.Build();

Console.WriteLine($"Indeksuję: {string.Join(", ", options.Sources)} (model embeddingów: {options.EmbeddingModel})");
var first = await app.Services.GetRequiredService<KnowledgeIngestor>().IngestAsync();
Console.WriteLine($"Gotowe: {first.Files} plików, {first.Chunks} fragmentów, nowych embeddingów: {first.NewEmbeddings}, {first.ElapsedMs} ms");

app.MapGet("/", () => Results.Text(
    "ToolShed.Rag\n" +
    "GET  /search?q=...&top=5  fragmenty i podobieństwo (bez modelu czatu)\n" +
    "GET  /ask?q=...           odpowiedź modelu ze źródłami\n" +
    "POST /ingest              ponowne indeksowanie dokumentów\n"));

app.MapGet("/search", async (string q, int? top, RagService rag, CancellationToken ct) =>
    Results.Ok(await rag.SearchAsync(q, top, ct)));

app.MapGet("/ask", async (string q, RagService rag, CancellationToken ct) =>
    Results.Ok(await rag.AskAsync(q, ct)));

app.MapPost("/ingest", async (KnowledgeIngestor ingestor, CancellationToken ct) =>
    Results.Ok(await ingestor.IngestAsync(ct)));

app.Run();
return 0;
