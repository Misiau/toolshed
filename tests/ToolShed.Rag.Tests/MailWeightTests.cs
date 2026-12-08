using Microsoft.SemanticKernel.Connectors.InMemory;

namespace ToolShed.Rag.Tests;

public class MailWeightTests
{
    private static KnowledgeChunk Chunk(string id, string type, string source) =>
        new() { Id = id, Type = type, Source = source, Text = id };

    private static readonly KnowledgeChunk Routine = Chunk("rutynowy", "mail", "docs/baza-wiedzy/maile/rutynowe/2026-01-17-046.md");
    private static readonly KnowledgeChunk Mail = Chunk("mail", "mail", "docs/baza-wiedzy/maile/2026-09-30-12.md");
    private static readonly KnowledgeChunk Point = Chunk("punkt", "punkt", "docs/baza-wiedzy/punkty/gdansk-wrzeszcz.md");

    [Fact]
    public void Source_weight_depends_on_mail_kind()
    {
        var o = new RagOptions { RoutineMailWeight = 0.5, MailWeight = 0.9 };

        Assert.Equal(0.5, RagService.SourceWeight(Routine, o));
        Assert.Equal(0.9, RagService.SourceWeight(Mail, o));
        Assert.Equal(1.0, RagService.SourceWeight(Point, o));
    }

    [Fact]
    public void Routine_mail_first_in_both_lists_loses_to_a_document_close_behind()
    {
        // Mail rutynowy jest pierwszy w obu listach, opis punktu trzeci w obu (tak było w pytaniu o Gdańsk).
        IReadOnlyList<(KnowledgeChunk, double)> vector = [(Routine, 0.9), (Mail, 0.8), (Point, 0.7)];
        IReadOnlyList<(KnowledgeChunk, double)> keyword = [(Routine, 9), (Mail, 8), (Point, 7)];
        var o = new RagOptions();

        var unweighted = RagService.Fuse([vector, keyword], _ => 1.0);
        var weighted = RagService.Fuse([vector, keyword], c => RagService.SourceWeight(c, o));

        Assert.Equal("rutynowy", unweighted[0].Chunk.Id);
        Assert.Equal(["mail", "punkt", "rutynowy"], weighted.Select(w => w.Chunk.Id));
    }

    [Fact]
    public void Weight_one_keeps_plain_rrf()
    {
        IReadOnlyList<(KnowledgeChunk, double)> list = [(Routine, 1), (Point, 1)];

        var fused = RagService.Fuse([list], _ => 1.0);

        Assert.Equal(1.0 / 61, fused[0].Score, 6);
        Assert.Equal(1.0 / 62, fused[1].Score, 6);
    }

    [Fact]
    public async Task Gdansk_opening_hours_question_returns_the_point_description()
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

        var hits = await rag.SearchAsync("Do której jest czynny punkt w Gdańsku w sobotę?", top: 5);

        Assert.Contains(hits, h => h.Source.EndsWith("punkty/gdansk-wrzeszcz.md"));
        Assert.True(hits.Count(h => h.Source.Contains("/rutynowe/")) <= 2, string.Join(", ", hits.Select(h => h.Source)));
    }
}
