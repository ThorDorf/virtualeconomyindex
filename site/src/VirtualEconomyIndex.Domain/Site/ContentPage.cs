namespace VirtualEconomyIndex.Domain.Site;

public sealed class ContentPage
{
    public int Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public ContentType ContentType { get; set; }
    public string SourcePath { get; set; } = string.Empty;
    public string UrlPath { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? AuthorSlug { get; set; }
    public short? GameIdentifier { get; set; }
    public string? RelatedEntityType { get; set; }
    public int? RelatedEntityIdentifier { get; set; }
    public DateOnly? PublishedOn { get; set; }
    public DateOnly UpdatedOn { get; set; }
    public bool IsDraft { get; set; }
    public string ContentHash { get; set; } = string.Empty;
}
