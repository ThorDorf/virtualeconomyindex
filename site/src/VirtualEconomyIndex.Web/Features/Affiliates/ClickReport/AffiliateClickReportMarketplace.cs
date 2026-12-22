namespace VirtualEconomyIndex.Web.Features.Affiliates.ClickReport;

/// <summary>The clicks one marketplace received in a month.</summary>
/// <param name="MarketplaceSlug">The slug of the marketplace.</param>
/// <param name="Clicks">All clicks of the month.</param>
/// <param name="EstimatedVisitors">Distinct address hashes per day, summed. The hash changes daily, so one person on two days counts twice.</param>
/// <param name="Breakdown">The clicks per dimension value; the clicks of one dimension add up to <paramref name="Clicks"/>.</param>
public sealed record AffiliateClickReportMarketplace(
    string MarketplaceSlug,
    int Clicks,
    int EstimatedVisitors,
    IReadOnlyList<AffiliateClickReportRow> Breakdown);
