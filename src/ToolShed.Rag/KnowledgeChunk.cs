using Microsoft.Extensions.VectorData;

namespace ToolShed.Rag;

/// <summary>
/// Jeden wpis w indeksie: fragment dokumentu, jego wektor i metadane.
/// Indeksujemy fragmenty, nie całe pliki: jeden dokument daje kilka wpisów.
/// </summary>
public sealed class KnowledgeChunk
{
    /// <summary>gemini-embedding-001 zwraca domyślnie 3072 liczby. Inny model = inna liczba wymiarów i nowy indeks.</summary>
    public const int Dimensions = 3072;

    [VectorStoreKey]
    public string Id { get; set; } = "";

    /// <summary>Ścieżka pliku względem repozytorium, np. docs/baza-wiedzy/sprzet/kosiarka-spalinowa.md.</summary>
    [VectorStoreData(IsIndexed = true)]
    public string Source { get; set; } = "";

    /// <summary>Tytuł dokumentu (pierwszy nagłówek #).</summary>
    [VectorStoreData]
    public string Title { get; set; } = "";

    /// <summary>Nagłówek sekcji (## albo ###), z której pochodzi fragment.</summary>
    [VectorStoreData]
    public string Heading { get; set; } = "";

    /// <summary>Pole „typ” z nagłówka pliku (frontmatter): mail, procedura, cennik, aneks…</summary>
    [VectorStoreData(IsIndexed = true)]
    public string Type { get; set; } = "";

    /// <summary>Cały frontmatter jako tekst „klucz: wartość; …” (daty, status, nadawca).</summary>
    [VectorStoreData]
    public string Metadata { get; set; } = "";

    /// <summary>Treść fragmentu: to trafia do embeddingu i do promptu.</summary>
    [VectorStoreData]
    public string Text { get; set; } = "";

    [VectorStoreVector(Dimensions, DistanceFunction = DistanceFunction.CosineSimilarity)]
    public ReadOnlyMemory<float> Vector { get; set; }
}
