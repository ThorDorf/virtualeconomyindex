namespace VirtualEconomyIndex.Domain.Site;

public sealed class SearchDocument
{
    public int Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public SearchDocumentType DocumentType { get; set; }
    public int EntityIdentifier { get; set; }
    public short? GameIdentifier { get; set; }
    public string Title { get; set; } = string.Empty;
    public string SearchText { get; set; } = string.Empty;
    public string UrlPath { get; set; } = string.Empty;
    public string? ImageFileName { get; set; }
    public int PopularityScore { get; set; }
}
