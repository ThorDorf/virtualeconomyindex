namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A <c>container_rarity_odds</c> row with its rarity.</summary>
internal sealed class ContainerPageTierRow
{
    public short RarityIdentifier { get; init; }

    public string RarityKey { get; init; } = string.Empty;

    public string RarityName { get; init; } = string.Empty;

    public string RarityColourHex { get; init; } = string.Empty;

    public short SortOrder { get; init; }

    public decimal Probability { get; init; }
}
