#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>
/// One row of the single statement: the variant, left joined to one priced, displayed and not expired listing summary.
/// The summary members are <c>null</c> when the variant has no such summary.
/// </summary>
internal sealed class MarketplaceComparisonSourceRow
{
    public int ItemIdentifier { get; init; }

    public short GameIdentifier { get; init; }

    public short? MarketplaceIdentifier { get; init; }

    public string? MarketplaceConnectorName { get; init; }

    public string? MarketplaceName { get; init; }

    public string? MarketplaceSlug { get; init; }

    public MarketplaceType? MarketplaceType { get; init; }

    public short? MarketplaceSortOrder { get; init; }

    public string? CurrencyCode { get; init; }

    public decimal? LowestPrice { get; init; }

    public int? Quantity { get; init; }

    public decimal? HighestBuyOrderPrice { get; init; }

    public string? ListingUrl { get; init; }

    public DateTime? LastSeenAtUtc { get; init; }

    public DateTime? ReportedAtUtc { get; init; }

    public int? SalesCountLast24Hours { get; init; }
}
