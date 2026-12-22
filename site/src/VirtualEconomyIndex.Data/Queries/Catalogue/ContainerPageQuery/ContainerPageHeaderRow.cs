using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The container, its item, game, key, reference prices, page state and newest valuation, read in one statement.</summary>
internal sealed class ContainerPageHeaderRow
{
    public short GameIdentifier { get; init; }

    public string GameSlug { get; init; } = string.Empty;

    public string GameName { get; init; } = string.Empty;

    public string GameShortName { get; init; } = string.Empty;

    public int ContainerIdentifier { get; init; }

    public ContainerType ContainerType { get; init; }

    public string? ContainerAttributesJson { get; init; }

    public int ItemIdentifier { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public string? ImageSourceUrl { get; init; }

    public string? ImageFileName { get; init; }

    /// <summary>The year, month and day of <c>released_on</c>, read as numbers: the provider cannot read a <c>DATE</c> into <see cref="DateOnly"/> in a projection.</summary>
    public int? ReleasedOnYear { get; init; }

    public int? ReleasedOnMonth { get; init; }

    public int? ReleasedOnDay { get; init; }

    public DateOnly? ReleasedOn =>
        this is { ReleasedOnYear: { } year, ReleasedOnMonth: { } month, ReleasedOnDay: { } day } ? new DateOnly(year, month, day) : null;

    public ItemStatus Status { get; init; }

    public int? VariantIdentifier { get; init; }

    public string? VariantSlug { get; init; }

    public decimal? ChangePercent24Hours { get; init; }

    public decimal? ChangePercent30Days { get; init; }

    public decimal? ReferencePrice { get; init; }

    public DateTime? ReferenceCalculatedAtUtc { get; init; }

    public int? KeyItemIdentifier { get; init; }

    public string? KeyName { get; init; }

    public string? KeySlug { get; init; }

    public decimal? KeyReferencePrice { get; init; }

    public DateTime? KeyReferenceCalculatedAtUtc { get; init; }

    public IndexState? IndexState { get; init; }

    public decimal? ExpectedValue { get; init; }

    public decimal? OpeningCost { get; init; }

    public decimal? ReturnRatio { get; init; }

    public decimal? PricedContentShare { get; init; }

    public DateTime? ValuationCalculatedAtUtc { get; init; }
}
