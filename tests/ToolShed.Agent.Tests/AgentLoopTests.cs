using System.Text.Json.Nodes;

namespace ToolShed.Agent.Tests;

// Testy pętli bez sieci i bez klucza: model to atrapa (FakeModel).
// Na tagu s05-start są czerwone, bo AgentLoop ma TODO 1-3. Zielone = pętla działa.
public class AgentLoopTests
{
    private static AgentLoop Loop(IChatModel model, ITool tool, AgentLimits? limits = null) =>
        new(model, [tool], limits ?? new AgentLimits());

    [Fact]
    public void Todo1_ToolDefinitions_UseOpenAiFunctionFormat()
    {
        var definitions = Loop(new FakeModel(), new EchoTool()).BuildToolDefinitions();

        var only = Assert.Single(definitions)!.AsObject();
        Assert.Equal("function", only["type"]!.GetValue<string>());
        Assert.Equal("echo", only["function"]!["name"]!.GetValue<string>());
        Assert.Equal("Returns the given text.", only["function"]!["description"]!.GetValue<string>());
        Assert.Equal("object", only["function"]!["parameters"]!["type"]!.GetValue<string>());
    }

    [Fact]
    public void Todo2_ToolCall_ResultGoesBackWithTheSameId()
    {
        var call = FakeModel.CallTool("call-1", "echo", """{"text":"ala"}""")["tool_calls"]![0]!.AsObject();

        var message = Loop(new FakeModel(), new EchoTool()).ExecuteToolCall(call);

        Assert.Equal("tool", message["role"]!.GetValue<string>());
        Assert.Equal("call-1", message["tool_call_id"]!.GetValue<string>());
        Assert.Equal("echo: ala", message["content"]!.GetValue<string>());
    }

    [Fact]
    public void Todo2_UnknownTool_IsAnErrorForTheModel_NotACrash()
    {
        var call = FakeModel.CallTool("call-2", "delete_everything", "{}")["tool_calls"]![0]!.AsObject();

        var message = Loop(new FakeModel(), new EchoTool()).ExecuteToolCall(call);

        Assert.Equal("call-2", message["tool_call_id"]!.GetValue<string>());
        Assert.Contains("delete_everything", message["content"]!.GetValue<string>());
    }

    [Fact]
    public void Todo2_BrokenArguments_AreAnErrorForTheModel_NotACrash()
    {
        var call = FakeModel.CallTool("call-3", "echo", "{to nie jest json")["tool_calls"]![0]!.AsObject();

        var message = Loop(new FakeModel(), new EchoTool()).ExecuteToolCall(call);

        Assert.StartsWith("Błąd", message["content"]!.GetValue<string>());
    }

    [Fact]
    public async Task Todo3_ModelCallsTool_ThenAnswers()
    {
        var model = new FakeModel(FakeModel.CallTool("call-1", "echo", """{"text":"ala"}"""), FakeModel.Answer("gotowe"));
        var tool = new EchoTool();

        var result = await Loop(model, tool).RunAsync("system", "cel");

        Assert.Equal(StopReason.Answer, result.Reason);
        Assert.Equal("gotowe", result.Answer);
        Assert.Equal(2, result.Steps);
        Assert.Equal(1, tool.Calls);
        // Drugi krok: model dostaje CAŁĄ historię: system, user, asystent z tool_calls, wynik narzędzia.
        var second = model.ReceivedMessages[1];
        Assert.Equal(["system", "user", "assistant", "tool"], second.Select(m => m!["role"]!.GetValue<string>()).ToArray());
        Assert.Equal("echo: ala", second[3]!["content"]!.GetValue<string>());
    }

    [Fact]
    public async Task Todo3_EveryStepSendsToolDefinitions()
    {
        var model = new FakeModel(FakeModel.CallTool("c", "echo", """{"text":"x"}"""), FakeModel.Answer("ok"));

        await Loop(model, new EchoTool()).RunAsync("system", "cel");

        Assert.All(model.ReceivedTools, tools => Assert.Single(tools));
    }

    [Fact]
    public async Task Todo3_StopsAtMaxSteps()
    {
        var replies = Enumerable.Range(1, 10).Select(i => FakeModel.CallTool($"c{i}", "echo", """{"text":"znowu"}""")).ToArray();

        var result = await Loop(new FakeModel(replies), new EchoTool(), new AgentLimits(MaxSteps: 3)).RunAsync("s", "cel");

        Assert.Equal(StopReason.MaxSteps, result.Reason);
        Assert.Equal(3, result.Steps);
    }

    [Fact]
    public async Task Todo3_StopsWhenTokenBudgetIsSpent()
    {
        var replies = Enumerable.Range(1, 10).Select(i => FakeModel.CallTool($"c{i}", "echo", """{"text":"znowu"}""")).ToArray();
        var model = new FakeModel(replies) { TokensPerCall = 1_000 };

        var result = await Loop(model, new EchoTool(), new AgentLimits(MaxTotalTokens: 2_500)).RunAsync("s", "cel");

        Assert.Equal(StopReason.Budget, result.Reason);
        Assert.Equal(3, result.Steps);
    }
}

public class ToolTests
{
    private static readonly string Root = FindRoot();

    [Fact]
    public void ReadFile_RefusesPathsOutsideTheRepo()
    {
        var tool = new ReadFileTool(Root);

        Assert.Throws<UnauthorizedAccessException>(() => tool.Execute(new JsonObject { ["path"] = "../../secret.txt" }));
    }

    [Fact]
    public void ReadFile_ReadsTheRules()
    {
        var text = new ReadFileTool(Root).Execute(new JsonObject { ["path"] = "docs/regulamin.md" });

        Assert.Contains("RENT-12", text);
    }

    [Fact]
    public void Quote_UsesThePricingCode()
    {
        var json = new QuoteTool().Execute(new JsonObject { ["itemId"] = 8, ["customerId"] = 2, ["from"] = "2026-12-02", ["to"] = "2026-12-03" });

        Assert.Contains("\"Total\":36", json);
    }

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ToolShed.sln")))
        {
            dir = dir.Parent;
        }

        return dir!.FullName;
    }
}
