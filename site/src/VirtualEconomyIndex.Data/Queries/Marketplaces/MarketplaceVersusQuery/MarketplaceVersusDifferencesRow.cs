#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>How the prices of two marketplaces differ over every variant both offer; the differences are percentages of the first.</summary>
internal sealed class MarketplaceVersusDifferencesRow
{
    public long PairCount { get; set; }

    public decimal? AverageDifference { get; set; }

    public decimal? MedianDifference { get; set; }

    public long CheaperFirstCount { get; set; }

    public long CheaperSecondCount { get; set; }
}
