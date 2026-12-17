#pragma warning disable CA1711 // The task names this type Collection; it maps the collections table (DAT-004).
namespace VirtualEconomyIndex.Domain.Catalogue;

public class Collection
{
    public int Identifier { get; set; }

    public short GameIdentifier { get; set; }

    public string SourceKey { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? ImageSourceUrl { get; set; }

    public DateOnly? ReleasedOn { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public List<CollectionItem> Items { get; set; } = [];
}
