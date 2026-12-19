using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// A container with the reference price of its item's default variant and its newest valuation, read in one statement.
/// Dates are read as numbers because the provider cannot read a <c>DATE</c> into <see cref="DateOnly"/> in a projection.
/// </summary>
internal sealed class ContainerListRow
{
    public int ContainerIdentifier { get; init; }

    public ContainerType ContainerType { get; init; }

    public string ItemName { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public string? ImageFileName { get; init; }

    public string? ImageSourceUrl { get; init; }

    public int? ReleasedOnYear { get; init; }

    public int? ReleasedOnMonth { get; init; }

    public int? ReleasedOnDay { get; init; }

    public ItemStatus Status { get; init; }

    public int? DefaultVariantIdentifier { get; init; }

    public decimal? ReferencePrice { get; init; }

    public DateTime? CalculatedAtUtc { get; init; }

    public decimal? ChangePercent7Days { get; init; }

    public decimal? ChangePercent30Days { get; init; }

    public int? TotalQuantity { get; init; }

    public decimal? ExpectedValue { get; init; }

    public decimal? OpeningCost { get; init; }

    public decimal? ReturnRatio { get; init; }

    public int? ValuationYear { get; init; }

    public int? ValuationMonth { get; init; }

    public int? ValuationDay { get; init; }
}
