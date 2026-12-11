using Microsoft.SemanticKernel.Connectors.InMemory;

namespace ToolShed.Rag.Tests;

public class HybridSearchTests
{
    [Fact]
    public void Uses_keywords_for_identifiers_but_keeps_vector_order_for_natural_questions()
    {
        Assert.True(HybridSearch.ShouldFuseKeywords("RENT-51"));
        Assert.True(HybridSearch.ShouldFuseKeywords("Co oznacza skrót KP?"));
        Assert.False(HybridSearch.ShouldFuseKeywords("Do której jest czynny punkt w Gdańsku w sobotę?"));

        var ranked = HybridSearch.Rank("Do której jest czynny punkt w Gdańsku w sobotę?",
            ["gdansk-point", "mail-gdansk"], ["mail-gdansk", "wroclaw-mail"]);

        Assert.Equal("gdansk-point", ranked[0]);
    }

    [Fact]
    public void Uses_normalized_keywords_for_parking_with_a_trailer()
    {
        const string question = "Gdzie zaparkuję z przyczepą w sobotę?";
        var root = RagOptions.FindRepoRoot(AppContext.BaseDirectory)!;
        var source = "docs/baza-wiedzy/punkty/poznan-jezyce.md";
        var content = File.ReadAllText(Path.Combine(root, source.Replace('/', Path.DirectorySeparatorChar)));
        var chunks = MarkdownChunker.Chunk(source, content);

        Assert.True(HybridSearch.ShouldFuseKeywords(question));
        Assert.Contains(HybridSearch.KeywordRank(question, chunks), chunk => chunk.Source == source);
    }

    [Fact]
    public void Adds_scenario_month_to_current_hours_queries_without_an_explicit_date()
    {
        var query = HybridSearch.AddScenarioDate("Do której jest czynny punkt w Gdańsku w sobotę?", new DateOnly(2026, 12, 8));

        Assert.Contains("grudniu 2026", query);
        Assert.Equal("Do której jest czynny punkt w Gdańsku w sobotę w maju?",
            HybridSearch.AddScenarioDate("Do której jest czynny punkt w Gdańsku w sobotę w maju?", new DateOnly(2026, 12, 8)));
    }

    [Fact]
    public void Does_not_add_opening_hours_context_to_a_parking_question()
    {
        const string question = "Gdzie zaparkuję z przyczepą w sobotę?";

        Assert.Equal(question, HybridSearch.AddScenarioDate(question, new DateOnly(2026, 12, 8)));
    }

    [Fact]
    public void Keyword_search_finds_exact_rule_code_and_short_abbreviation()
    {
        var chunks = new[]
        {
            new KnowledgeChunk { Id = "unrelated", Source = "mail.md", Text = "Punkt jest czynny w sobotę do 14." },
            new KnowledgeChunk { Id = "rent", Source = "regulamin.md", Text = "RENT-51 Dzień zwrotu jest dniem przeglądu." },
            new KnowledgeChunk { Id = "kp", Source = "slownik.md", Text = "KP oznacza kartę przeglądu po zwrocie." },
        };

        var rentResults = HybridSearch.KeywordRank("RENT-51", chunks);
        var kpResults = HybridSearch.KeywordRank("KP", chunks);

        Assert.Equal("rent", rentResults[0].Id);
        Assert.Equal("kp", kpResults[0].Id);
    }

    [Fact]
    public void Reciprocal_rank_fusion_promotes_a_result_ranked_by_both_methods()
    {
        var vector = new[] { "a", "b", "c" };
        var keyword = new[] { "b", "d", "a" };

        var ranked = HybridSearch.ReciprocalRankFusion(vector, keyword);

        Assert.Equal("b", ranked[0]);
        Assert.Contains("d", ranked);
        Assert.Contains("c", ranked);
    }
}

public class HybridSearchPipelineTests
{
    [Fact]
    public async Task Search_returns_the_Poznan_trailer_parking_source_for_a_saturday_question()
    {
        var root = RagOptions.FindRepoRoot(AppContext.BaseDirectory)!;
        var options = new RagOptions
        {
            RepoRoot = root,
            CachePath = Path.Combine(Path.GetTempPath(), "toolshed-r3", Guid.NewGuid() + ".json"),
        };
        var generator = new FakeEmbeddingGenerator();
        var collection = new InMemoryVectorStore().GetCollection<string, KnowledgeChunk>("r3-trailer-parking-test");
        var ingestor = new KnowledgeIngestor(generator, collection, new EmbeddingCache(options.CachePath), options);
        await ingestor.IngestAsync();
        var rag = new RagService(generator, new FakeChatClient(), collection, options, ingestor);

        var hits = await rag.SearchAsync("Gdzie zaparkuję z przyczepą w sobotę?");

        Assert.Contains(hits, hit => hit.Source == "docs/baza-wiedzy/punkty/poznan-jezyce.md");
    }

    [Fact]
    public async Task Search_uses_keyword_candidates_and_filters_archived_price_list()
    {
        var root = RagOptions.FindRepoRoot(AppContext.BaseDirectory)!;
        var options = new RagOptions
        {
            RepoRoot = root,
            Sources = ["docs/regulamin.md", "docs/baza-wiedzy/cenniki"],
            CachePath = Path.Combine(Path.GetTempPath(), "toolshed-r3", Guid.NewGuid() + ".json"),
        };
        var generator = new FakeEmbeddingGenerator();
        var collection = new InMemoryVectorStore().GetCollection<string, KnowledgeChunk>("r3-hybrid-test");
        var ingestor = new KnowledgeIngestor(generator, collection, new EmbeddingCache(options.CachePath), options);
        await ingestor.IngestAsync();
        var rag = new RagService(generator, new FakeChatClient(), collection, options, ingestor);

        var codeHits = await rag.SearchAsync("RENT-51", top: 5);
        var priceHits = await rag.SearchAsync("cennik kosiarka cena", top: 5);

        Assert.Contains(codeHits, hit => hit.Source == "docs/regulamin.md" && hit.Text.Contains("RENT-51"));
        Assert.DoesNotContain(priceHits, hit => hit.Source.EndsWith("cennik-2024.md", StringComparison.Ordinal));
        Assert.Contains(priceHits, hit => hit.Source.EndsWith("cennik-2026.md", StringComparison.Ordinal));
    }
}
