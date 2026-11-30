using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace ToolShed.Agent;

/// <summary>Odpowiedź modelu: cała wiadomość asystenta (tekst albo tool_calls) i liczba tokenów tego wywołania.</summary>
public record ModelReply(JsonObject Message, int TotalTokens);

/// <summary>Model językowy widziany przez pętlę. W testach podstawiamy atrapę, w programie Gemini.</summary>
public interface IChatModel
{
    Task<ModelReply> CompleteAsync(JsonArray messages, JsonArray tools, CancellationToken ct = default);
}

/// <summary>
/// Gemini przez endpoint zgodny z OpenAI: POST {BaseUrl}chat/completions, klucz w nagłówku Authorization: Bearer.
/// Model nie ma pamięci: w każdym kroku wysyłamy CAŁĄ historię rozmowy i definicje narzędzi.
/// </summary>
public sealed class GeminiChatModel : IChatModel
{
    public const string BaseUrl = "https://generativelanguage.googleapis.com/v1beta/openai/";

    private readonly HttpClient _http;
    private readonly string _model;

    public GeminiChatModel(string apiKey, string model, HttpClient? http = null)
    {
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        _http.BaseAddress ??= new Uri(BaseUrl);
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        _model = model;
    }

    public async Task<ModelReply> CompleteAsync(JsonArray messages, JsonArray tools, CancellationToken ct = default)
    {
        var body = new JsonObject
        {
            ["model"] = _model,
            ["messages"] = messages.DeepClone(),
            ["tools"] = tools.DeepClone(),
            ["tool_choice"] = "auto",
        };

        using var content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
        using var response = await _http.PostAsync("chat/completions", content, ct);
        var text = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            // Treść błędu od API pomaga (np. 429 = limit darmowego planu); klucza w niej nie ma.
            throw new HttpRequestException($"Gemini zwrócił {(int)response.StatusCode}: {text}");
        }

        var json = JsonNode.Parse(text) ?? throw new InvalidOperationException("Pusta odpowiedź modelu.");
        var message = json["choices"]?[0]?["message"]?.AsObject()
            ?? throw new InvalidOperationException($"Brak choices[0].message w odpowiedzi: {text}");
        var tokens = json["usage"]?["total_tokens"]?.GetValue<int>() ?? 0;

        // Oddajemy wiadomość w całości: pętla dopisze ją do historii bez przepisywania pól.
        return new ModelReply((JsonObject)message.DeepClone(), tokens);
    }
}
