namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Case;

/// <summary>
/// The numbers and names the data summary of a case page is built from (playbook section 3.4). A number that does not
/// exist is <see langword="null"/>; a family whose sentence needs it does not apply.
/// </summary>
/// <param name="CaseName">The display name of the case.</param>
/// <param name="CasePrice">The current price of the case in United States dollars.</param>
/// <param name="ExpectedValue">The average value of the contents of one case in United States dollars.</param>
/// <param name="ReturnPercent">The expected value as a percentage of the case price, before the key cost.</param>
/// <param name="IsInActiveDropPool">Whether the case is in the active drop pool.</param>
/// <param name="LeftDropPoolOn">The date the case left the drop pool.</param>
/// <param name="ChangeSinceDropPoolExitPercent">The signed price change since the case left the drop pool; positive is a rise.</param>
/// <param name="ThirtyDayChangePercent">The signed price change over 30 days; positive is a rise.</param>
/// <param name="TopItemCount">The number of items that make up the top share of the expected value.</param>
/// <param name="TopItemsValueSharePercent">The share of the expected value that comes from those items.</param>
/// <param name="TopItemName">The item with the largest share of the expected value.</param>
/// <param name="TopItemValueSharePercent">The share of the expected value that comes from that item.</param>
/// <param name="MarketplaceCount">The number of marketplaces that list the case.</param>
/// <param name="CheapestMarketplaceName">The marketplace with the lowest price.</param>
/// <param name="LowestPrice">The lowest price across marketplaces.</param>
/// <param name="HighestPrice">The highest price across marketplaces.</param>
public sealed record CaseSummaryFacts(
    string CaseName,
    decimal? CasePrice = null,
    decimal? ExpectedValue = null,
    decimal? ReturnPercent = null,
    bool IsInActiveDropPool = false,
    DateOnly? LeftDropPoolOn = null,
    decimal? ChangeSinceDropPoolExitPercent = null,
    decimal? ThirtyDayChangePercent = null,
    int? TopItemCount = null,
    decimal? TopItemsValueSharePercent = null,
    string? TopItemName = null,
    decimal? TopItemValueSharePercent = null,
    int MarketplaceCount = 0,
    string? CheapestMarketplaceName = null,
    decimal? LowestPrice = null,
    decimal? HighestPrice = null);
