using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Data.Queries.Home;

internal sealed class HomePageMoverRow
{
    public MoversDirection Direction { get; init; }

    public short Position { get; init; }

    public string GameSlug { get; init; } = string.Empty;

    public short GameSortOrder { get; init; }

    public string ItemName { get; init; } = string.Empty;

    public string ItemSlug { get; init; } = string.Empty;

    public string VariantLabel { get; init; } = string.Empty;

    public string VariantSlug { get; init; } = string.Empty;

    public decimal Price { get; init; }

    public decimal ChangePercent { get; init; }

    public DateTime CalculatedAtUtc { get; init; }

    public bool IsVariantPageServed { get; init; }

    public string? ImageSourceUrl { get; init; }
}
