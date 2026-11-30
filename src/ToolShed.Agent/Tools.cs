using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ToolShed.Agent;

/// <summary>
/// Narzędzie, które pętla pokazuje modelowi. Model widzi tylko Name, Description i Parameters (JSON Schema);
/// Execute wykonuje NASZ kod, nie model.
/// </summary>
public interface ITool
{
    string Name { get; }
    string Description { get; }
    JsonObject Parameters { get; }
    string Execute(JsonObject arguments);
}

/// <summary>Wspólne: ścieżki tylko wewnątrz repozytorium (to jest nasza „piaskownica”).</summary>
public static class RepoPaths
{
    public static string Resolve(string root, string relative)
    {
        var fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(Path.Combine(fullRoot, relative));
        if (!full.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase) && full + Path.DirectorySeparatorChar != fullRoot)
        {
            throw new UnauthorizedAccessException($"Odmowa: ścieżka „{relative}” wychodzi poza repozytorium.");
        }

        return full;
    }

    public static bool IsIgnored(string path) =>
        path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(p => p is "bin" or "obj" or ".git" or ".vs" or "TestResults");
}

public sealed class ListFilesTool(string root) : ITool
{
    public string Name => "list_files";
    public string Description => "Lists files in a directory of the ToolShed repository (recursive, without bin/obj/.git). Use it to find where code or docs live.";
    public JsonObject Parameters => new()
    {
        ["type"] = "object",
        ["properties"] = new JsonObject
        {
            ["path"] = new JsonObject { ["type"] = "string", ["description"] = "Directory relative to the repo root, e.g. \"src/ToolShed\". Empty = repo root." },
        },
    };

    public string Execute(JsonObject arguments)
    {
        var relative = arguments["path"]?.GetValue<string>() ?? "";
        var dir = RepoPaths.Resolve(root, relative);
        var files = Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(root, f))
            .Where(f => !RepoPaths.IsIgnored(f))
            .OrderBy(f => f)
            .Take(200)
            .ToList();
        return files.Count == 0 ? "(brak plików)" : string.Join('\n', files.Select(f => f.Replace('\\', '/')));
    }
}

public sealed class ReadFileTool(string root) : ITool
{
    public string Name => "read_file";
    public string Description => "Reads a text file from the ToolShed repository. Business rules RENT-xx are in docs/regulamin.md.";
    public JsonObject Parameters => new()
    {
        ["type"] = "object",
        ["properties"] = new JsonObject
        {
            ["path"] = new JsonObject { ["type"] = "string", ["description"] = "File path relative to the repo root, e.g. \"docs/regulamin.md\"." },
        },
        ["required"] = new JsonArray("path"),
    };

    public string Execute(JsonObject arguments)
    {
        var relative = arguments["path"]?.GetValue<string>() ?? throw new ArgumentException("Brak argumentu path.");
        return File.ReadAllText(RepoPaths.Resolve(root, relative));
    }
}

/// <summary>Domenowe narzędzie: wycena z PricingService, bez HTTP i bez uruchamiania API.</summary>
public sealed class QuoteTool : ITool
{
    private readonly PricingService _pricing = new();

    public string Name => "get_quote";
    public string Description => "Calculates the rental price in PLN for one item and one customer between two dates (both days inclusive), using the current ToolShed pricing code. Sample items: 1-8, customers: 1-4.";
    public JsonObject Parameters => new()
    {
        ["type"] = "object",
        ["properties"] = new JsonObject
        {
            ["itemId"] = new JsonObject { ["type"] = "integer", ["description"] = "Item id (1-8)." },
            ["customerId"] = new JsonObject { ["type"] = "integer", ["description"] = "Customer id (1-4)." },
            ["from"] = new JsonObject { ["type"] = "string", ["description"] = "Pick-up date, YYYY-MM-DD." },
            ["to"] = new JsonObject { ["type"] = "string", ["description"] = "Return date, YYYY-MM-DD." },
        },
        ["required"] = new JsonArray("itemId", "customerId", "from", "to"),
    };

    public string Execute(JsonObject arguments)
    {
        var item = SampleData.Items.FirstOrDefault(i => i.Id == arguments["itemId"]!.GetValue<int>())
            ?? throw new ArgumentException("Nie ma takiego sprzętu.");
        var customer = SampleData.Customers.FirstOrDefault(c => c.Id == arguments["customerId"]!.GetValue<int>())
            ?? throw new ArgumentException("Nie ma takiego klienta.");
        var quote = _pricing.Quote(item, customer,
            DateOnly.Parse(arguments["from"]!.GetValue<string>()),
            DateOnly.Parse(arguments["to"]!.GetValue<string>()));
        return JsonSerializer.Serialize(new { item = item.Name, customer = customer.Name, customer.IsMember, quote });
    }
}

/// <summary>
/// Uruchamia dotnet test. Zanim cokolwiek uruchomi, pyta człowieka (approve): to jest nasza wersja
/// „approval_policy = on-request” z Codexa.
/// </summary>
public sealed class RunTestsTool(string root, Func<string, bool> approve) : ITool
{
    public string Name => "run_tests";
    public string Description => "Runs `dotnet test` for the whole ToolShed solution and returns the summary (last lines of the output). Slow (~30 s).";
    public JsonObject Parameters => new() { ["type"] = "object", ["properties"] = new JsonObject() };

    public string Execute(JsonObject arguments)
    {
        if (!approve("dotnet test"))
        {
            return "Człowiek odmówił uruchomienia testów.";
        }

        var psi = new ProcessStartInfo("dotnet", "test --nologo")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var process = Process.Start(psi)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(TimeSpan.FromMinutes(5)))
        {
            process.Kill(entireProcessTree: true);
            return "Przerwano: testy trwały ponad 5 minut.";
        }

        var lines = (output.Result + error.Result).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        return $"exit code {process.ExitCode}\n" + string.Join('\n', lines.TakeLast(40));
    }
}
