using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

internal sealed class GameHubMoverRow
{
    public MoversDirection Direction { get; init; }

    public short Position { get; init; }

    public int ItemIdentifier { get; init; }

    public string ItemName { get; init; } = string.Empty;

    public string ItemSlug { get; init; } = string.Empty;

    public string VariantSlug { get; init; } = string.Empty;

    public string VariantLabel { get; init; } = string.Empty;

    public string? ImageFileName { get; init; }

    public string? ImageSourceUrl { get; init; }

    public decimal Price { get; init; }

    public decimal PreviousPrice { get; init; }

    public decimal ChangePercent { get; init; }

    public DateTime CalculatedAtUtc { get; init; }
}
