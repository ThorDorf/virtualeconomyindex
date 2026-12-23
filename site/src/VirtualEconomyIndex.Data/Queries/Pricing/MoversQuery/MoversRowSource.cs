#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

internal sealed class MoversRowSource
{
    public short Position { get; init; }

    public int VariantIdentifier { get; init; }

    public string ItemName { get; init; } = string.Empty;

    public string ItemSlug { get; init; } = string.Empty;

    public string VariantLabel { get; init; } = string.Empty;

    public string VariantSlug { get; init; } = string.Empty;

    public string? ImageFileName { get; init; }

    public string? ItemClassKey { get; init; }

    public string? ImageSourceUrl { get; init; }

    public decimal Price { get; init; }

    public decimal PreviousPrice { get; init; }

    public decimal ChangePercent { get; init; }

    public int? LiquidityScore { get; init; }

    public string? ContainerUrlPath { get; init; }

    public DateTime CalculatedAtUtc { get; init; }
}
