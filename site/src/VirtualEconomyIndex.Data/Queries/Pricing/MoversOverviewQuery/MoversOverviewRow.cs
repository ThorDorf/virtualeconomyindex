#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>One row of the statement of <see cref="MoversOverviewQuery"/>.</summary>
internal sealed class MoversOverviewRow
{
    public required string GameSlug { get; init; }

    public required string GameName { get; init; }

    public string? CurrencyCode { get; init; }

    public MoversDirection Direction { get; init; }

    public DateTime CalculatedAtUtc { get; init; }

    public required string ItemName { get; init; }

    public required string ItemSlug { get; init; }

    public required string VariantLabel { get; init; }

    public required string VariantSlug { get; init; }

    public string? ImageSourceUrl { get; init; }

    public decimal Price { get; init; }

    public decimal ChangePercent { get; init; }

    public string? ContainerPagePath { get; init; }
}
