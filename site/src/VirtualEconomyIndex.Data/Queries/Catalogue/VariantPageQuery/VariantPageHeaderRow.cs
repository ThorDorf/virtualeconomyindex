#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The row of the statement that reads the variant with its game, item, page state and reference price.</summary>
internal sealed class VariantPageHeaderRow
{
    public short GameIdentifier { get; init; }

    public string GameSlug { get; init; } = string.Empty;

    public string GameName { get; init; } = string.Empty;

    public string GameShortName { get; init; } = string.Empty;

    public int ItemIdentifier { get; init; }

    public string ItemName { get; init; } = string.Empty;

    public string ItemSlug { get; init; } = string.Empty;

    public string? ImageSourceUrl { get; init; }

    public string? ImageFileName { get; init; }

    public int VariantIdentifier { get; init; }

    public string VariantSlug { get; init; } = string.Empty;

    public string VariantLabel { get; init; } = string.Empty;

    public string? AttributesJson { get; init; }

    public string? MarketHashName { get; init; }

    public Domain.Site.IndexState? IndexState { get; init; }

    public decimal? ReferencePrice { get; init; }

    public DateTime? CalculatedAtUtc { get; init; }

    public decimal? SpreadPercent { get; init; }

    public int? LiquidityScore { get; init; }

    public decimal? ChangePercent24Hours { get; init; }

    public decimal? ChangePercent7Days { get; init; }

    public decimal? ChangePercent30Days { get; init; }
}
