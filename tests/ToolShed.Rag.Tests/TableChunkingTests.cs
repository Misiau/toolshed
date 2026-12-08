using Microsoft.SemanticKernel.Connectors.InMemory;

namespace ToolShed.Rag.Tests;

public class TableChunkingTests
{
    private const string PriceList =
        "---\ntyp: cennik\nobowiazuje_od: 2026-01-01\n---\n\n# Cennik ToolShed 2026\n\n" +
        "## Stawki dzienne (zł brutto za dzień)\n| Sprzęt | Stawka | Minimalna kaucja |\n|---|---|---|\n" +
        "| Wiertarka udarowa | 25 | 100 |\n| Kosiarka spalinowa | 60 | 200 |\n\n" +
        "Rabaty weekendowe i członkowskie: regulamin (RENT-30, RENT-31).\n";

    [Fact]
    public void Each_table_row_becomes_its_own_chunk_with_headers()
    {
        var chunks = MarkdownChunker.Chunk("docs/cennik.md", PriceList);

        var mower = Assert.Single(chunks, c => c.Text.Contains("Kosiarka"));
        Assert.Equal("Cennik ToolShed 2026 > Stawki dzienne (zł brutto za dzień)\n\nSprzęt: Kosiarka spalinowa; Stawka: 60; Minimalna kaucja: 200", mower.Text);
        Assert.DoesNotContain("Wiertarka", mower.Text);
        Assert.Equal("cennik", mower.Type);
        Assert.Contains("obowiazuje_od: 2026-01-01", mower.Metadata);
    }

    [Fact]
    public void Text_around_the_table_stays_in_a_separate_chunk()
    {
        var chunks = MarkdownChunker.Chunk("docs/cennik.md", PriceList);

        Assert.Equal(3, chunks.Count);
        var prose = Assert.Single(chunks, c => c.Text.Contains("RENT-30"));
        Assert.DoesNotContain("|", prose.Text);
    }

    [Fact]
    public void Pipes_without_a_separator_line_are_not_a_table()
    {
        var (prose, rows) = MarkdownChunker.SplitTables("infolinia 800 123 456 | pon.-pt. 8-18");

        Assert.Empty(rows);
        Assert.Equal("infolinia 800 123 456 | pon.-pt. 8-18", prose);
    }

    [Fact]
    public async Task Price_questions_find_the_current_price_list_row()
    {
        var root = RagOptions.FindRepoRoot(AppContext.BaseDirectory)!;
        var options = new RagOptions
        {
            RepoRoot = root,
            CachePath = Path.Combine(Path.GetTempPath(), "toolshed-rag-tests", Guid.NewGuid() + ".json"),
            Today = new DateOnly(2026, 12, 8),
        };
        var gen = new FakeEmbeddingGenerator();
        var collection = new InMemoryVectorStore().GetCollection<string, KnowledgeChunk>("test");
        var keywords = new KeywordIndex();
        await new KnowledgeIngestor(gen, collection, new EmbeddingCache(options.CachePath), options, keywords).IngestAsync();
        var rag = new RagService(gen, new FakeChatClient(), collection, options, keywords);

        // Atrapa embeddingów to worek słów: „kosiarki” ≠ „Kosiarka”, „zapłaci” ≠ „stawka”. Sprawdzamy więc tylko,
        // że wiersz cennika jest w top 10 (przed zmianą cała tabela była jednym fragmentem i przegrywała z mailami).
        // Pytanie 20 i dokładną pozycję sprawdza dopiero przebieg na prawdziwym modelu.
        var price = await rag.SearchAsync("Ile kosztuje doba wypożyczenia kosiarki spalinowej?", top: 10);
        Assert.True(price.Any(h => h.Source.EndsWith("cennik-2026.md") && h.Text.Contains("Stawka: 60")),
            string.Join(", ", price.Select(h => h.Source)));

        var cleaning = await rag.SearchAsync("Ile kosztuje czyszczenie zabrudzonego sprzętu przy zwrocie?");
        Assert.Contains(cleaning, h => h.Source.EndsWith("cennik-2026.md") && h.Text.Contains("20 zł"));
    }
}
