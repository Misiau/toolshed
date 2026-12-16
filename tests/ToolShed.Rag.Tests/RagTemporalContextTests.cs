using Microsoft.SemanticKernel.Connectors.InMemory;

namespace ToolShed.Rag.Tests;

public class RagTemporalContextTests
{
    [Fact]
    public async Task Ask_includes_source_metadata_and_scenario_date_in_prompt()
    {
        var embeddings = new FakeEmbeddingGenerator();
        var chat = new FakeChatClient();
        var collection = new InMemoryVectorStore().GetCollection<string, KnowledgeChunk>("temporal-context-test");
        await collection.EnsureCollectionExistsAsync();
        await collection.UpsertAsync(
        [
            new KnowledgeChunk
            {
                Id = "cennik#0",
                Source = "docs/baza-wiedzy/cenniki/cennik-2026.md",
                Title = "Cennik ToolShed 2026",
                Heading = "Stawki",
                Type = "cennik",
                Metadata = "obowiazuje_od: 2026-01-01; obowiazuje_do: ; status: obowiązujący",
                Text = "Stawka dzienna kosiarki: 60 zł.",
                Vector = FakeEmbeddingGenerator.Vectorize("cennik stawka kosiarki"),
            },
        ]);

        var rag = new RagService(embeddings, chat, collection, new RagOptions { TopK = 1 });

        await rag.AskAsync("Jaka jest aktualna stawka kosiarki?");

        var system = chat.LastMessages[0].Text;
        var user = chat.LastMessages[1].Text;
        Assert.Contains("8 grudnia 2026", system);
        Assert.Contains("archiwalne", system);
        Assert.Contains("Sprawdzaj wszystkie podane fragmenty", system);
        Assert.Contains("odpowiedź warunkową", system);
        Assert.Contains("status: obowiązujący", user);
        Assert.Contains("obowiazuje_od: 2026-01-01", user);
    }

    [Fact]
    public void Default_top_k_includes_enough_candidates_for_combined_questions()
    {
        Assert.Equal(20, new RagOptions().TopK);
    }
}
