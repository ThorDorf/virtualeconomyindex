namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>How many summaries of one marketplace were seen within the freshness window.</summary>
public sealed record FreshShareRow(string MarketplaceName, long SummaryCount, long FreshCount)
{
    /// <summary>The fresh share in percent, or null when the marketplace has no summaries.</summary>
    public double? FreshPercent => SummaryCount == 0 ? null : 100.0 * FreshCount / SummaryCount;
}
