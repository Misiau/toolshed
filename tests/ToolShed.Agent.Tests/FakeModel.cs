using System.Text.Json.Nodes;

namespace ToolShed.Agent.Tests;

/// <summary>Atrapa modelu: oddaje przygotowane odpowiedzi po kolei i zapamiętuje, co dostała.</summary>
public sealed class FakeModel(params JsonObject[] replies) : IChatModel
{
    private readonly Queue<JsonObject> _replies = new(replies);

    public List<JsonArray> ReceivedMessages { get; } = [];
    public List<JsonArray> ReceivedTools { get; } = [];
    public int TokensPerCall { get; init; } = 100;

    public Task<ModelReply> CompleteAsync(JsonArray messages, JsonArray tools, CancellationToken ct = default)
    {
        ReceivedMessages.Add((JsonArray)messages.DeepClone());
        ReceivedTools.Add((JsonArray)tools.DeepClone());
        var next = _replies.Count > 0 ? _replies.Dequeue() : Answer("koniec atrapy");
        return Task.FromResult(new ModelReply((JsonObject)next.DeepClone(), TokensPerCall));
    }

    public static JsonObject Answer(string text) => new() { ["role"] = "assistant", ["content"] = text };

    public static JsonObject CallTool(string id, string name, string argumentsJson) => new()
    {
        ["role"] = "assistant",
        ["content"] = null,
        ["tool_calls"] = new JsonArray(new JsonObject
        {
            ["id"] = id,
            ["type"] = "function",
            ["function"] = new JsonObject { ["name"] = name, ["arguments"] = argumentsJson },
        }),
    };
}

/// <summary>Narzędzie testowe: zwraca tekst z argumentu „text” i liczy wywołania.</summary>
public sealed class EchoTool : ITool
{
    public int Calls { get; private set; }
    public string Name => "echo";
    public string Description => "Returns the given text.";
    public JsonObject Parameters => new()
    {
        ["type"] = "object",
        ["properties"] = new JsonObject { ["text"] = new JsonObject { ["type"] = "string" } },
        ["required"] = new JsonArray("text"),
    };

    public string Execute(JsonObject arguments)
    {
        Calls++;
        return "echo: " + arguments["text"]!.GetValue<string>();
    }
}
