namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A <c>container_contents</c> row with its item and rarity.</summary>
internal sealed class ContainerPageContentRow
{
    public int ItemIdentifier { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public string? ImageSourceUrl { get; init; }

    public string? ImageFileName { get; init; }

    public string? AttributesJson { get; init; }

    public bool IsSpecialItem { get; init; }

    public decimal? DropProbability { get; init; }

    public short? RarityIdentifier { get; init; }

    public string? RarityKey { get; init; }

    public string? RarityName { get; init; }

    public string? RarityColourHex { get; init; }

    public short? RaritySortOrder { get; init; }
}
