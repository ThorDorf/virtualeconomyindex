#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>The marketplace comparison page (data model section 7, row <c>MarketplaceVersus</c>).</summary>
/// <param name="First">The marketplace of <c>firstSlug</c>.</param>
/// <param name="Second">The marketplace of <c>secondSlug</c>.</param>
/// <param name="IsCanonicalOrder">True when <c>firstSlug</c> sorts before <c>secondSlug</c> ordinally.</param>
/// <param name="OverlapCount">Variants with a current price on both marketplaces.</param>
/// <param name="AveragePriceDifferencePercent">Average of (second − first) ÷ first × 100, 4 decimals; <c>null</c> without overlap.</param>
/// <param name="MedianPriceDifferencePercent">Median of the same figure, 4 decimals; <c>null</c> without overlap.</param>
/// <param name="CheaperCountFirst">Overlapping variants that are cheaper on the first marketplace.</param>
/// <param name="CheaperCountSecond">Overlapping variants that are cheaper on the second marketplace.</param>
/// <param name="SampleItems">Up to 50 overlapping variants with liquidity score of at least 50, largest difference first, measured against the higher of the two prices.</param>
public sealed record MarketplaceVersusReadModel(
    MarketplaceVersusMarketplaceReadModel First,
    MarketplaceVersusMarketplaceReadModel Second,
    bool IsCanonicalOrder,
    int OverlapCount,
    decimal? AveragePriceDifferencePercent,
    decimal? MedianPriceDifferencePercent,
    int CheaperCountFirst,
    int CheaperCountSecond,
    IReadOnlyList<MarketplaceVersusSampleItemReadModel> SampleItems);
