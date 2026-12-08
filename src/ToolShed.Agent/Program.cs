using System.Text.Json;
using System.Text.Json.Nodes;
using ToolShed.Agent;

// Własna pętla agenta na ToolShed. Uruchomienie (PowerShell):
//   $env:GEMINI_API_KEY = "<klucz z AI Studio>"   # tylko w tej sesji terminala, nigdy w pliku w repo
//   dotnet run --project src/ToolShed.Agent -- "Ile zapłaci Anna (klient 1) za namiot (sprzęt 8) od soboty 5.12 do niedzieli 6.12.2026?"
// Opcjonalnie: $env:GEMINI_MODEL = "gemini-3.6-flash"; flaga --save-trace zapisuje całą historię do docs/runs/.
// Lokalnie przez Ollamę (bez klucza): OLLAMA_MODEL=qwen4:35b-a3b dotnet run --project src/ToolShed.Agent -- "..."
//   Opcjonalnie OLLAMA_BASE_URL (domyślnie http://localhost:11434/v1/). Model musi wspierać narzędzia (tools).

var ollamaModel = Environment.GetEnvironmentVariable("OLLAMA_MODEL");
string modelName;
GeminiChatModel chat;
if (!string.IsNullOrWhiteSpace(ollamaModel))
{
    // Ollama ma endpoint zgodny z OpenAI: ten sam klient, inny adres; klucz jest ignorowany.
    var baseUrl = Environment.GetEnvironmentVariable("OLLAMA_BASE_URL") ?? "http://localhost:11434/v1/";
    var http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromMinutes(10) };
    modelName = ollamaModel;
    chat = new GeminiChatModel("ollama", modelName, http);
}
else
{
    var key = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
    if (string.IsNullOrWhiteSpace(key))
    {
        Console.Error.WriteLine("Brak zmiennej środowiskowej GEMINI_API_KEY (albo OLLAMA_MODEL dla lokalnej Ollamy). Ustaw ją w terminalu: $env:GEMINI_API_KEY = \"...\"");
        return 1;
    }

    modelName = Environment.GetEnvironmentVariable("GEMINI_MODEL") ?? "gemini-3.8-flash";
    chat = new GeminiChatModel(key, modelName);
}

var saveTrace = args.Contains("--save-trace");
string goal;

var root = FindRepoRoot();

// Jak Codex: AGENTS.md trafia do instrukcji systemowych na starcie każdej rozmowy.
var agentsMd = File.ReadAllText(Path.Combine(root, "AGENTS.md"));
var systemPrompt = $"""
    Jesteś agentem pracującym w repozytorium ToolShed. Odpowiadasz po polsku, krótko.
    Masz narzędzia; używaj ich, zamiast zgadywać. Nie zmieniasz plików (nie masz takiego narzędzia).
    Instrukcje projektu (AGENTS.md):
    {agentsMd}
    """;

goal = string.Join(' ', args.Where(a => a != "--save-trace"));
if (string.IsNullOrWhiteSpace(goal))
{
    goal = "Jakie masz narzędzia? Odpowiedz jednym zdaniem.";
}

var tools = new List<ITool>
{
    new ListFilesTool(root),
    new ReadFileTool(root),
    new QuoteTool(),
    new RunTestsTool(root, Approve),
};

// Bonus S05: tu dodasz narzędzie delegate, czyli subagenta z czystą historią (opis w issue).

var loop = new AgentLoop(chat, tools, new AgentLimits(), Console.WriteLine);
Console.WriteLine($"model: {modelName}\ncel: {goal}\n");

var result = await loop.RunAsync(systemPrompt, goal);

Console.WriteLine($"\n== {result.Reason}, kroki: {result.Steps}, tokeny: {result.TotalTokens} ==");
Console.WriteLine(result.Answer ?? "(brak odpowiedzi końcowej)");

if (saveTrace)
{
    var dir = Path.Combine(root, "docs", "runs");
    Directory.CreateDirectory(dir);
    var file = Path.Combine(dir, $"trace-{DateTime.Now:yyyyMMdd-HHmmss}.json");
    File.WriteAllText(file, result.Messages.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine($"Historia zapisana: {Path.GetRelativePath(root, file)}");
}

return 0;

static bool Approve(string action)
{
    Console.Write($"\nAgent chce uruchomić: {action}. Zgoda? [t/N] ");
    return Console.ReadLine()?.Trim().ToLowerInvariant() is "t" or "tak" or "y";
}

static string FindRepoRoot()
{
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ToolShed.sln")))
    {
        dir = dir.Parent;
    }

    return dir?.FullName ?? throw new InvalidOperationException("Uruchom z katalogu repozytorium ToolShed.");
}
