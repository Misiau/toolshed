// ToolShed.Rag: proste API z RAG nad bazą wiedzy ToolShed (docs/baza-wiedzy + docs/regulamin.md).
// Start: $env:GEMINI_API_KEY = "<klucz>"; dotnet run --project src/ToolShed.Rag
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

var apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.Error.WriteLine("Brak zmiennej środowiskowej GEMINI_API_KEY. Ustaw ją w tym terminalu: $env:GEMINI_API_KEY = \"<klucz>\"");
    return 1;
}

var options = RagOptions.FromEnvironment();
var openAi = new OpenAIClient(new ApiKeyCredential(apiKey), new OpenAIClientOptions { Endpoint = new Uri(RagOptions.GeminiBaseUrl) });

var builder = WebApplication.CreateBuilder(args);
if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
    builder.WebHost.UseUrls("http://localhost:5090");

builder.Services.AddSingleton(options);
builder.Services.AddSingleton(openAi.GetEmbeddingClient(options.EmbeddingModel).AsIEmbeddingGenerator());
builder.Services.AddSingleton(openAi.GetChatClient(options.ChatModel).AsIChatClient());
// Magazyn wektorów w pamięci procesu. Zamiana na Qdrant, pgvector albo Azure AI Search = inny konektor tutaj.
builder.Services.AddSingleton<VectorStoreCollection<string, KnowledgeChunk>>(
    new InMemoryVectorStore().GetCollection<string, KnowledgeChunk>("baza-wiedzy"));
builder.Services.AddSingleton(new EmbeddingCache(options.CachePath));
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
