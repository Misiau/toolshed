using System.Text.Json.Nodes;

namespace ToolShed.Agent;

/// <summary>Limity pętli: bez nich agent może krążyć w nieskończoność i palić tokeny.</summary>
public record AgentLimits(int MaxSteps = 12, int MaxTotalTokens = 200_000, int MaxToolResultChars = 8_000);

public enum StopReason { Answer, MaxSteps, Budget }

/// <summary>Wynik: dlaczego pętla się zatrzymała, ostatnia odpowiedź, liczba kroków, zużyte tokeny i pełna historia.</summary>
public record AgentResult(StopReason Reason, string? Answer, int Steps, int TotalTokens, JsonArray Messages);

/// <summary>
/// Pętla agenta, czyli to, co Codex, OpenCode i Claude Code robią w środku:
/// model → (wywołania narzędzi → wyniki do historii) → model → … aż do odpowiedzi albo limitu.
/// </summary>
public sealed class AgentLoop(IChatModel model, IReadOnlyList<ITool> tools, AgentLimits limits, Action<string>? trace = null)
{
    private readonly Action<string> _trace = trace ?? (_ => { });

    /// <summary>
    /// TODO 1 (S05): definicje narzędzi w formacie OpenAI „tools”:
    /// [ { "type": "function", "function": { "name", "description", "parameters" } }, … ]
    /// </summary>
    public JsonArray BuildToolDefinitions()
    {
        // Wskazówka: przejdź po `tools` i dla każdego zbuduj JsonObject. Parameters skopiuj przez DeepClone().
        throw new NotImplementedException("TODO 1: definicje narzędzi w formacie OpenAI (testy Todo1_*).");
    }

    /// <summary>
    /// TODO 2 (S05): wykonaj jedno wywołanie narzędzia z odpowiedzi modelu i zwróć wiadomość do historii:
    /// { "role": "tool", "tool_call_id": "&lt;id z wywołania&gt;", "content": "&lt;wynik albo opis błędu&gt;" }.
    /// Wywołanie wygląda tak: { "id": "…", "type": "function", "function": { "name": "…", "arguments": "{…}" } }.
    /// Uwaga: "arguments" to TEKST z JSON-em. Błąd narzędzia nie może wywrócić pętli: model ma go zobaczyć.
    /// </summary>
    public JsonObject ExecuteToolCall(JsonObject call)
    {
        // Wskazówki:
        // - id: call["id"], nazwa: call["function"]["name"], argumenty: call["function"]["arguments"] (tekst!)
        // - argumenty sparsuj: JsonNode.Parse(tekst)?.AsObject()
        // - nieznane narzędzie, zepsute argumenty, wyjątek z Execute → content z opisem błędu (try/catch)
        // - wynik dłuższy niż limits.MaxToolResultChars utnij i dopisz, że ucięto
        // - _trace(...) pomaga zobaczyć, co się dzieje
        throw new NotImplementedException("TODO 2: wykonanie wywołania narzędzia (testy Todo2_*).");
    }

    /// <summary>
    /// TODO 3 (S05): pętla. Krok = jedno wywołanie modelu z CAŁĄ historią.
    /// Odpowiedź modelu dopisz do historii w całości. Brak tool_calls = odpowiedź końcowa.
    /// Są tool_calls = wykonaj każde, dopisz wyniki, następny krok. Pilnuj MaxSteps i MaxTotalTokens.
    /// </summary>
    public async Task<AgentResult> RunAsync(string systemPrompt, string goal, CancellationToken ct = default)
    {
        // Wskazówki:
        // - historia: JsonArray z wiadomościami { "role": "system" } i { "role": "user" }
        // - w każdym kroku: await model.CompleteAsync(historia, BuildToolDefinitions(), ct)
        // - reply.Message dopisz do historii W CAŁOŚCI (nie przepisuj pól: Gemini może dodać własne)
        // - reply.Message["tool_calls"] as JsonArray: brak albo pusta = odpowiedź końcowa (reply.Message["content"])
        // - dla każdego wywołania: historia.Add(ExecuteToolCall(...))
        // - sumuj reply.TotalTokens; stop przy limits.MaxTotalTokens (StopReason.Budget) i po limits.MaxSteps
        await Task.CompletedTask;
        throw new NotImplementedException("TODO 3: pętla agenta (testy Todo3_*).");
    }
}
