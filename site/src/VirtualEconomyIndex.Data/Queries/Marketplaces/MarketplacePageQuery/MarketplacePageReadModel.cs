#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>The marketplace profile page (data model section 7, row <c>MarketplacePage</c>).</summary>
/// <param name="Marketplace">The marketplace.</param>
/// <param name="IndexState">The state of its <c>Marketplace</c> page; <c>Hidden</c> when it has no <c>page_index_states</c> row.</param>
/// <param name="Fees">The configured fees with their verification date (<see cref="MarketplaceFeeSettings.VerifiedOn"/>).</param>
/// <param name="CoverageByGame">Per game: variants with a current price here and all variants of the game, ordered by game name.</param>
/// <param name="CheapestShare">
/// The Counter-Strike 2 rows of <c>reference_prices</c> whose lowest marketplace is this one, divided by all priced rows of the game, 4 decimals
/// (the same figure as <c>CheapestShare</c> of <c>MarketplaceList</c>).
/// </param>
/// <param name="CheapestShareHistory">
/// Always empty: the data model has no table that stores the history of this share, so it cannot be read. A later task
/// that adds such a table fills the list.
/// </param>
/// <param name="CheapestItems">Up to 20 variants where this marketplace has the lowest ask, largest saving first.</param>
/// <param name="ProfileContent">The <c>MarketplaceProfile</c> content page of this marketplace; <c>null</c> when none exists.</param>
/// <param name="OtherMarketplaces">The other displayed marketplaces, ordered by name.</param>
public sealed record MarketplacePageReadModel(
    MarketplacePageMarketplaceReadModel Marketplace,
    IndexState IndexState,
    MarketplaceFeeSettings Fees,
    IReadOnlyList<MarketplacePageCoverageReadModel> CoverageByGame,
    decimal CheapestShare,
    IReadOnlyList<MarketplacePageCheapestSharePointReadModel> CheapestShareHistory,
    IReadOnlyList<MarketplacePageCheapestItemReadModel> CheapestItems,
    MarketplacePageProfileContentReadModel? ProfileContent,
    IReadOnlyList<MarketplacePageOtherMarketplaceReadModel> OtherMarketplaces);
