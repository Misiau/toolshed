namespace ToolShed.Rag.Tests;

public class EmailCleanerTests
{
    [Fact]
    public void Removes_quoted_reply_signature_and_mobile_footer_but_keeps_answer()
    {
        var mail = "---\ntyp: mail\ndata: 2026-11-14\n---\n# Cena\n\nStawka dzienna wynosi 60 zł.\n\n--\nZespół Obsługi\n\n> W dniu 2026-11-14 Klient napisał:\n> Ile kosztuje doba?\n> Wysłano z mojego telefonu. Ta wiadomość może zawierać informacje poufne.";

        var chunks = MarkdownChunker.Chunk("docs/baza-wiedzy/maile/test.md", mail);
        var text = string.Join("\n", chunks.Select(chunk => chunk.Text));

        Assert.Contains("Stawka dzienna wynosi 60 zł", text);
        Assert.DoesNotContain("Zespół Obsługi", text);
        Assert.DoesNotContain("Klient napisał", text);
        Assert.DoesNotContain("Wysłano z mojego telefonu", text);
        Assert.Contains("data: 2026-11-14", chunks[0].Metadata);
    }

    [Fact]
    public void Does_not_strip_signature_like_text_from_non_mail_documents()
    {
        const string content = "# Procedura\n\nKrok pierwszy.\n\n--\nWażna instrukcja.";

        var chunks = MarkdownChunker.Chunk("docs/baza-wiedzy/procedury/test.md", content);

        Assert.Contains("Ważna instrukcja", chunks[0].Text);
    }
}
