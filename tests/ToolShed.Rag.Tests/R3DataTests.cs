using Microsoft.SemanticKernel.Connectors.InMemory;

namespace ToolShed.Rag.Tests;

public class R3CsvTests
{
    [Theory]
    [InlineData("Ile reklamacji przyszło w październiku 2026?", "4 reklamacje")]
    [InlineData("Ile reklamacji było we wrześniu 2026?", "3 reklamacje")]
    public void Counts_complaints_in_the_requested_month(string question, string expected)
    {
        var root = RagOptions.FindRepoRoot(AppContext.BaseDirectory)!;

        var result = ComplaintCsv.TryAnswer(question, root);

        Assert.NotNull(result);
        Assert.Contains(expected, result.Answer);
        Assert.Contains("dane/reklamacje-2026.csv", result.Sources[0].Source);
    }

    [Fact]
    public void Leaves_other_questions_for_regular_rag()
    {
        var root = RagOptions.FindRepoRoot(AppContext.BaseDirectory)!;

        Assert.Null(ComplaintCsv.TryAnswer("Ile reklamacji przyszło w październiku 2025?", root));
        Assert.Null(ComplaintCsv.TryAnswer("Jak rozpatrujecie reklamację?", root));
    }

    [Fact]
    public async Task Ask_uses_csv_count_without_calling_the_chat_model()
    {
        var root = RagOptions.FindRepoRoot(AppContext.BaseDirectory)!;
        var chat = new FakeChatClient();
        var collection = new InMemoryVectorStore().GetCollection<string, KnowledgeChunk>("r3-csv-test");
        var rag = new RagService(new FakeEmbeddingGenerator(), chat, collection, new RagOptions { RepoRoot = root });

        var result = await rag.AskAsync("Ile reklamacji przyszło w październiku 2026?");

        Assert.Contains("4 reklamacje", result.Answer);
        Assert.Empty(chat.LastMessages);
        Assert.Contains("reklamacje-2026.csv", result.Sources[0].Source);
    }
}

public class R3SourceValidityTests
{
    [Fact]
    public void Excludes_archived_expired_and_future_sources()
    {
        var asOf = new DateOnly(2026, 12, 8);

        Assert.False(SourceValidity.IsValid("status: archiwalny", asOf));
        Assert.False(SourceValidity.IsValid("obowiazuje_do: 2025-12-31", asOf));
        Assert.False(SourceValidity.IsValid("obowiazuje_od: 2027-01-01", asOf));
        Assert.True(SourceValidity.IsValid("obowiazuje_od: 2024-01-01; obowiazuje_do: 2026-12-08", asOf));
        Assert.True(SourceValidity.IsValid("obowiazuje_od: 2026-01-01; obowiazuje_do: ", asOf));
        Assert.True(SourceValidity.IsValid("data: 2026-11-14", asOf));
    }
}
