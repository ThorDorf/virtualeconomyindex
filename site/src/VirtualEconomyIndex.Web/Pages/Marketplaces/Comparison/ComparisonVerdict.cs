namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Comparison;

/// <summary>What one sentence of the verdict is about; the resource keys start with these names.</summary>
public enum ComparisonVerdictKind
{
    LowerPrice,
    LowerSellerFee,
    LargerCoverage,
}

/// <summary>One finding: the marketplace it favours and the two numbers that show it.</summary>
/// <param name="Kind">What was compared.</param>
/// <param name="Marketplace">The marketplace with the better number.</param>
/// <param name="OtherMarketplace">The other one.</param>
/// <param name="Value">The number of <paramref name="Marketplace"/>; for the price how many percent less the median item costs there.</param>
/// <param name="OtherValue">The number of <paramref name="OtherMarketplace"/>; null for the price.</param>
public sealed record ComparisonVerdict(
    ComparisonVerdictKind Kind,
    string Marketplace,
    string OtherMarketplace,
    decimal Value,
    decimal? OtherValue = null);
