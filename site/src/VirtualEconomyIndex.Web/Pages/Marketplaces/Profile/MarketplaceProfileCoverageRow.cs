namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;

/// <summary>One row of the coverage table: the items of one game with a current price, and all items of the game.</summary>
public sealed record MarketplaceProfileCoverageRow(string Game, string PricedCount, string TotalCount);
