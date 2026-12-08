using Microsoft.SemanticKernel.Connectors.InMemory;

namespace ToolShed.Rag.Tests;

public class MailCleanerTests
{
    private const string Mail =
        "Dzień dobry Panie Tomaszu,\nreklamacja uznana: zwracamy 60 zł.\n\n--\nZespół Obsługi Klienta ToolShed\n" +
        "infolinia 800 123 456 | pon.-pt. 8-18\nToolShed Sp. z o.o., ul. Przykładowa 1, 00-001 Warszawa, KRS 0000000000\n\n" +
        "> W dniu 2026-10-03 Tomasz Kaczmarek <tomasz.kaczmarek@example.com> napisał(a):\n> Dzień dobry,\n" +
        "> kosiarka nie odpaliła.\n> \n> --\n> Pozdrawiam serdecznie\n> Tomasz Kaczmarek\n" +
        "> Wysłano z mojego telefonu. Ta wiadomość może zawierać informacje poufne. Jeśli nie jesteś adresatem, usuń ją.";

    [Fact]
    public void Removes_footers_and_keeps_the_reply_and_the_customer_question()
    {
        var clean = MailCleaner.Clean(Mail);

        Assert.Contains("reklamacja uznana: zwracamy 60 zł.", clean);
        Assert.Contains("Wiadomość klienta (Tomasz Kaczmarek, 2026-10-03):", clean);
        Assert.Contains("kosiarka nie odpaliła.", clean);
        Assert.DoesNotContain("KRS", clean);
        Assert.DoesNotContain("infolinia 800", clean);
        Assert.DoesNotContain("Wysłano z mojego telefonu", clean);
        Assert.DoesNotContain("Pozdrawiam", clean);
        Assert.DoesNotContain("example.com", clean);
        Assert.DoesNotContain(">", clean);
    }

    [Fact]
    public void Reply_key_ignores_the_quoted_question()
    {
        var a = MailCleaner.Clean("stawka to 60 zł.\n\n--\nstopka\n\n> W dniu 2026-11-27 Anna A <a@x.pl> napisał(a):\n> Ile kosztuje?");
        var b = MailCleaner.Clean("stawka to 60 zł.\n\n--\nstopka\n\n> W dniu 2026-05-01 Jan B <b@x.pl> napisał(a):\n> Ile kosztuje?");

        Assert.NotEqual(a, b);
        Assert.Equal(MailCleaner.ReplyKey(a), MailCleaner.ReplyKey(b));
    }

    [Fact]
    public void Chunker_cleans_only_mails()
    {
        var mail = MarkdownChunker.Chunk("m.md", "---\ntyp: mail\ndata: 2026-10-03\n---\n\n# Temat\n\n" + Mail);
        var manual = MarkdownChunker.Chunk("i.md", "---\ntyp: instrukcja\n---\n\n# Instrukcja\n\n## A\ntekst\n\n--\nKRS 0000000000");

        Assert.DoesNotContain("KRS", Assert.Single(mail).Text);
        Assert.Contains("KRS", Assert.Single(manual).Text);
    }
}

public class DocumentValidityTests
{
    private static readonly DateOnly Today = new(2026, 12, 8);

    [Theory]
    [InlineData("typ: cennik; obowiazuje_od: 2024-01-01; obowiazuje_do: 2025-12-31; status: archiwalny", false)]
    [InlineData("typ: aneks; dotyczy: RENT-20; obowiazuje_od: 2024-01-01; obowiazuje_do: 2025-12-31", false)]
    [InlineData("typ: cennik; obowiazuje_od: 2026-01-01; obowiazuje_do: ; status: obowiązujący", true)]
    [InlineData("typ: komunikat; obowiazuje_od: 2027-01-01", false)]
    [InlineData("typ: mail; data: 2025-02-13", true)]
    [InlineData("", true)]
    public void Detects_documents_valid_today(string metadata, bool expected) =>
        Assert.Equal(expected, DocumentValidity.IsCurrent(metadata, Today));

    [Fact]
    public void Prompt_metadata_keeps_dates_and_drops_addresses()
    {
        var meta = DocumentValidity.ForPrompt("typ: mail; data: 2026-11-27; od: obsluga@toolshed.example; do: x@example.com; temat: Cena");

        Assert.Equal("typ: mail; data: 2026-11-27", meta);
    }
}

public class KeywordIndexTests
{
    [Fact]
    public void Tokenize_cuts_polish_endings_and_keeps_codes()
    {
        Assert.Equal(KeywordIndex.Tokenize("soboty").Single(), KeywordIndex.Tokenize("sobotę").Single());
        Assert.Equal(["rent", "70"], KeywordIndex.Tokenize("RENT-70"));
        Assert.Empty(KeywordIndex.Tokenize("Czy jest?"));
    }

    [Fact]
    public void Bm25_prefers_the_chunk_with_the_rare_words()
    {
        var index = new KeywordIndex();
        index.Build([
            new KnowledgeChunk { Id = "a", Text = "Namiot 4-osobowy: rozkładanie we dwie osoby." },
            new KnowledgeChunk { Id = "b", Text = "Klient z zaległym zwrotem nie wypożycza (RENT-70)." },
            new KnowledgeChunk { Id = "c", Text = "Namiot musi być suchy przy zwrocie." },
        ]);

        var hits = index.Search("Czy klient z zaległym zwrotem może wypożyczyć namiot?", 3);

        Assert.Equal("b", hits[0].Chunk.Id);
    }
}

public class ComplaintsToolTests
{
    private static ComplaintsTool Tool() =>
        new(new RagOptions { RepoRoot = RagOptions.FindRepoRoot(AppContext.BaseDirectory)! });

    [Fact]
    public void Counts_complaints_in_october_2026()
    {
        var result = Tool().Count(miesiac: "2026-10");

        Assert.Contains("Liczba reklamacji: 4.", result);
    }

    [Fact]
    public void Filters_by_point_and_status()
    {
        var expected = Tool().Load().Count(c => c.Point == "Gdańsk" && c.Status == "uznana");

        Assert.Contains($"Liczba reklamacji: {expected}.", Tool().Count(punkt: "gdańsk", status: "uznana"));
    }

    [Fact]
    public void Is_exposed_to_the_model_as_a_function()
    {
        var fn = Tool().AsAIFunction();

        Assert.Equal(ComplaintsTool.Name, fn.Name);
        Assert.Contains("miesiac", fn.JsonSchema.ToString());
    }
}

/// <summary>Cała ścieżka na prawdziwej bazie wiedzy z atrapą embeddingów: filtr dat, hybryda, bez duplikatów, prompt.</summary>
public class HybridSearchTests
{
    private static readonly DateOnly Today = new(2026, 12, 8);

    private static async Task<(RagService Rag, FakeChatClient Chat)> BuildAsync()
    {
        var root = RagOptions.FindRepoRoot(AppContext.BaseDirectory) ?? throw new InvalidOperationException("Brak repo");
        var options = new RagOptions
        {
            RepoRoot = root,
            CachePath = Path.Combine(Path.GetTempPath(), "toolshed-rag-tests", Guid.NewGuid() + ".json"),
            Today = Today,
        };
        var gen = new FakeEmbeddingGenerator();
        var chat = new FakeChatClient();
        var collection = new InMemoryVectorStore().GetCollection<string, KnowledgeChunk>("test");
        var keywords = new KeywordIndex();
        await new KnowledgeIngestor(gen, collection, new EmbeddingCache(options.CachePath), options, keywords).IngestAsync();
        return (new RagService(gen, chat, collection, options, keywords, new ComplaintsTool(options)), chat);
    }

    [Fact]
    public async Task Archived_documents_never_come_back()
    {
        var (rag, _) = await BuildAsync();

        var hits = await rag.SearchAsync("Ile kosztuje czyszczenie zabrudzonego sprzętu przy zwrocie?", top: 10);

        Assert.DoesNotContain(hits, h => h.Source.EndsWith("cennik-2024.md"));
        Assert.Contains(hits, h => h.Source.EndsWith("cennik-2026.md"));
    }

    [Fact]
    public async Task Late_fee_question_skips_the_expired_annex()
    {
        var (rag, _) = await BuildAsync();

        var hits = await rag.SearchAsync("Ile zapłacę za 4 dni spóźnienia ze zwrotem?");

        Assert.DoesNotContain(hits, h => h.Source.Contains("aneks-2024"));
    }

    [Fact]
    public async Task Keywords_find_the_rule_about_overdue_returns()
    {
        var (rag, _) = await BuildAsync();

        var hits = await rag.SearchAsync("Czy klient z zaległym zwrotem może wypożyczyć namiot?");

        Assert.Contains(hits, h => h.Text.Contains("zaległym zwrotem"));
    }

    [Fact]
    public async Task Identical_routine_replies_appear_once()
    {
        var (rag, _) = await BuildAsync();

        var hits = await rag.SearchAsync("Ile kosztuje doba wypożyczenia kosiarki spalinowej?", top: 10);

        var keys = hits.Select(h => MailCleaner.ReplyKey(h.Text)).ToList();
        Assert.Equal(keys.Count, keys.Distinct().Count());
    }

    [Fact]
    public async Task Prompt_has_today_and_fragment_metadata()
    {
        var (rag, chat) = await BuildAsync();

        await rag.AskAsync("Do której jest czynny punkt w Gdańsku w sobotę?");

        var system = chat.LastMessages.First().Text;
        Assert.Contains("Dziś jest 2026-12-08", system);
        Assert.Contains("Nie znalazłem tego w dokumentach", system);
        Assert.Contains(ComplaintsTool.Name, system);
        Assert.Matches(@"\[1\] \(źródło: [^;)]+; typ: ", chat.LastMessages.Last().Text);
    }
}
