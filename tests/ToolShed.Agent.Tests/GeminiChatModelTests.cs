using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace ToolShed.Agent.Tests;

// Klient HTTP bez sieci: podmieniony handler łapie żądanie i oddaje gotową odpowiedź w formacie OpenAI.
public class GeminiChatModelTests
{
    private sealed class CaptureHandler(string responseJson, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Request = request;
            Body = await request.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(status) { Content = new StringContent(responseJson, Encoding.UTF8, "application/json") };
        }
    }

    private const string ToolCallResponse = """
        {"choices":[{"index":0,"finish_reason":"tool_calls","message":{"role":"assistant","content":null,
          "tool_calls":[{"id":"call_abc","type":"function","function":{"name":"read_file","arguments":"{\"path\":\"AGENTS.md\"}"}}]}}],
         "usage":{"prompt_tokens":900,"completion_tokens":20,"total_tokens":920}}
        """;

    [Fact]
    public async Task SendsOpenAiCompatibleRequest_ToGeminiEndpoint()
    {
        var handler = new CaptureHandler(ToolCallResponse);
        var model = new GeminiChatModel("test-key", "gemini-test", new HttpClient(handler));

        await model.CompleteAsync(new JsonArray(new JsonObject { ["role"] = "user", ["content"] = "hej" }), new JsonArray());

        Assert.Equal("https://generativelanguage.googleapis.com/v1beta/openai/chat/completions", handler.Request!.RequestUri!.ToString());
        Assert.Equal("Bearer", handler.Request.Headers.Authorization!.Scheme);
        var body = JsonNode.Parse(handler.Body!)!;
        Assert.Equal("gemini-test", body["model"]!.GetValue<string>());
        Assert.Equal("hej", body["messages"]![0]!["content"]!.GetValue<string>());
        Assert.NotNull(body["tools"]);
    }

    [Fact]
    public async Task ReturnsWholeAssistantMessage_AndTokenUsage()
    {
        var model = new GeminiChatModel("k", "m", new HttpClient(new CaptureHandler(ToolCallResponse)));

        var reply = await model.CompleteAsync(new JsonArray(), new JsonArray());

        Assert.Equal(920, reply.TotalTokens);
        Assert.Equal("call_abc", reply.Message["tool_calls"]![0]!["id"]!.GetValue<string>());
    }

    [Fact]
    public async Task ApiError_IsReportedWithStatusAndBody()
    {
        var model = new GeminiChatModel("k", "m", new HttpClient(new CaptureHandler("""{"error":{"message":"quota"}}""", HttpStatusCode.TooManyRequests)));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => model.CompleteAsync(new JsonArray(), new JsonArray()));

        Assert.Contains("429", ex.Message);
        Assert.Contains("quota", ex.Message);
    }
}
