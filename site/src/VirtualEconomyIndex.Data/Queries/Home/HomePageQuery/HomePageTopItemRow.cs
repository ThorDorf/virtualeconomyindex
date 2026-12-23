namespace VirtualEconomyIndex.Data.Queries.Home;

internal sealed class HomePageTopItemRow
{
    public string GameSlug { get; init; } = string.Empty;

    public string ItemName { get; init; } = string.Empty;

    public string ItemSlug { get; init; } = string.Empty;

    public string? ImageFileName { get; init; }

    public string? ImageSourceUrl { get; init; }

    public decimal Price { get; init; }

    public decimal? ChangePercent24Hours { get; init; }

    public decimal? ChangePercent7Days { get; init; }

    public decimal? ChangePercent30Days { get; init; }

    public decimal ListedValue { get; init; }

    public DateTime CalculatedAtUtc { get; init; }

    public int VariantIdentifier { get; init; }

    public string? VersionLabel { get; init; }
}
