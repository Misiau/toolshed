// ToolShed.Mcp: serwer MCP (stdio) dla ToolShed. Uruchamia go harness (Codex, OpenCode, Claude Code), nie Ty.
// Instrukcja podłączenia: docs/warsztat-s06.md.
//
// Ważne w stdio: standardowe wyjście (stdout) należy do protokołu MCP (JSON-RPC).
// Każdy Console.WriteLine psuje połączenie. Logi i komunikaty idą na stderr.
//
// Rozgrzanie indeksu embeddingów przed podłączeniem (kilka minut za pierwszym razem):
//   $env:GEMINI_API_KEY = "<klucz>"; dotnet run --project src/ToolShed.Mcp -- --ingest
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ToolShed;
using ToolShed.Mcp;
using ToolShed.Rag;

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Logging.SetMinimumLevel(LogLevel.Warning);

var options = RagOptions.FromEnvironment();
builder.Services.AddSingleton(options);
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IItemRepository>(_ => new InMemoryItemRepository(SampleData.Items));
builder.Services.AddSingleton<ICustomerRepository>(_ => new InMemoryCustomerRepository(SampleData.Customers));
builder.Services.AddSingleton<ILoanRepository>(services =>
{
    var loans = new InMemoryLoanRepository();
    var today = services.GetRequiredService<IClock>().Today;
    const int overdueItemId = 5;
    loans.Add(new Loan
    {
        ItemId = overdueItemId,
        CustomerId = 2,
        ItemName = SampleData.Items.Single(item => item.Id == overdueItemId).Name,
        PickupDate = today.AddDays(-6),
        DueDate = today.AddDays(-3),
        TotalPrice = 60m,
        Deposit = 140m,
    });
    return loans;
});
builder.Services.AddSingleton<PricingService>();
builder.Services.AddSingleton<KnowledgeSearch>();
builder.Services.AddSingleton(_ => ComplaintData.Load(Path.Combine(options.RepoRoot, "docs", "baza-wiedzy", "dane", "reklamacje-2026.csv")));

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

var app = builder.Build();

if (args.Contains("--ingest"))
{
    var search = app.Services.GetRequiredService<KnowledgeSearch>();
    Console.Error.WriteLine(await search.WarmUpAsync());
    return;
}

await app.RunAsync();
