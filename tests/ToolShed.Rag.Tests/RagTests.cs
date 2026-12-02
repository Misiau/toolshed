using Microsoft.SemanticKernel.Connectors.InMemory;

namespace ToolShed.Rag.Tests;

public class MarkdownChunkerTests
{
    [Fact]
    public void Splits_by_headings_and_reads_frontmatter()
    {
        var md = "---\ntyp: instrukcja\naktualizacja: 2026-03-15\n---\n\n# Kosiarka\n\n## Dane\nSilnik 140 cm3.\n\n## Olej\nSAE 30, 0,6 l.\n";

        var chunks = MarkdownChunker.Chunk("docs/x.md", md);

        Assert.Equal(2, chunks.Count);
        Assert.Equal("Olej", chunks[1].Heading);
        Assert.Equal("instrukcja", chunks[1].Type);
        Assert.Contains("aktualizacja: 2026-03-15", chunks[1].Metadata);
        Assert.StartsWith("Kosiarka > Olej", chunks[1].Text);
    }

    [Fact]
    public void Splits_long_section_by_paragraphs()
    {
        var para = new string('a', 400);
        var md = "# Długi\n\n## Sekcja\n" + string.Join("\n\n", Enumerable.Repeat(para, 6));

        var chunks = MarkdownChunker.Chunk("docs/y.md", md, maxChars: 1000);

        Assert.True(chunks.Count >= 3);
        Assert.All(chunks, c => Assert.StartsWith("Długi > Sekcja", c.Text));
    }
}

public class RagPipelineTests
{
    private static (KnowledgeIngestor Ingestor, RagService Rag, FakeEmbeddingGenerator Gen, FakeChatClient Chat, RagOptions Options) Build(string cachePath)
    {
        var root = RagOptions.FindRepoRoot(AppContext.BaseDirectory) ?? throw new InvalidOperationException("Brak repo");
        var options = new RagOptions { RepoRoot = root, CachePath = cachePath };
        var gen = new FakeEmbeddingGenerator();
        var chat = new FakeChatClient();
        var collection = new InMemoryVectorStore().GetCollection<string, KnowledgeChunk>("test");
        var cache = new EmbeddingCache(cachePath);
        return (new KnowledgeIngestor(gen, collection, cache, options), new RagService(gen, chat, collection, options), gen, chat, options);
    }

    private static string TempCache() => Path.Combine(Path.GetTempPath(), "toolshed-rag-tests", Guid.NewGuid() + ".json");

    [Fact]
    public async Task Ingests_the_whole_knowledge_base()
    {
        var (ingestor, _, _, _, options) = Build(TempCache());
        var expectedFiles = Directory.GetFiles(Path.Combine(options.RepoRoot, "docs", "baza-wiedzy"), "*.md", SearchOption.AllDirectories).Length + 1;

        var result = await ingestor.IngestAsync();

        Assert.Equal(expectedFiles, result.Files);
        Assert.True(result.Chunks > result.Files, $"za mało fragmentów: {result.Chunks}");
        Assert.Equal(result.Chunks, result.NewEmbeddings);
    }

    [Fact]
    public async Task Second_ingest_uses_the_cache()
    {
        var path = TempCache();
        await Build(path).Ingestor.IngestAsync();

        var (ingestor, _, gen, _, _) = Build(path);
        var second = await ingestor.IngestAsync();

        Assert.Equal(0, second.NewEmbeddings);
        Assert.Equal(0, gen.Texts);
    }

    [Fact]
    public async Task Search_finds_the_mower_manual_for_an_oil_question()
    {
        var (ingestor, rag, _, _, _) = Build(TempCache());
        await ingestor.IngestAsync();

        var hits = await rag.SearchAsync("jaki olej silnikowy do kosiarki spalinowej", top: 3);

        Assert.Contains("sprzet/kosiarka-spalinowa.md", hits[0].Source);
        Assert.Equal(1, hits[0].Rank);
    }

    [Fact]
    public async Task Ask_sends_numbered_fragments_with_sources_and_returns_them()
    {
        var (ingestor, rag, _, chat, options) = Build(TempCache());
        await ingestor.IngestAsync();

        var result = await rag.AskAsync("Ile kosztuje kosiarka spalinowa za dzień?");

        Assert.Equal(options.TopK, result.Sources.Count);
        var user = chat.LastMessages.Last().Text;
        Assert.Contains("[1] (źródło: ", user);
        Assert.Contains("Pytanie: Ile kosztuje kosiarka spalinowa za dzień?", user);
        Assert.Contains("Nie znalazłem tego w dokumentach", chat.LastMessages.First().Text);
        Assert.Equal("Kosiarka kosztuje 60 zł za dzień [1].", result.Answer);
    }
}
