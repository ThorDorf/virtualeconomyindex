#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="GameSlug">The slug of the game, such as <c>cs2</c>.</param>
/// <param name="OldestPriceDate">The oldest day whose closing prices may be used.</param>
/// <param name="NewestPriceDate">The newest day whose closing prices may be used; it must be over, so its prices no longer change.</param>
/// <param name="MinimumPrice">The lowest closing price of an item, in United States dollars or in the currency of the game (decision URL-3).</param>
/// <param name="MinimumMarketplaceCount">The lowest number of marketplaces behind the closing price.</param>
/// <param name="MinimumQuantity">The lowest number of listed units behind the closing price.</param>
/// <param name="MaximumItemCount">The number of items to read.</param>
/// <param name="RequiresPicture">Whether an item without a picture is left out.</param>
/// <param name="Trades">
/// The trades that choose the items of a game whose prices come from its own exchange, where nothing is listed for sale. Null for
/// a game with marketplaces: its items are chosen by listed value.
/// </param>
public sealed record HigherOrLowerItemsRequest(
    string GameSlug,
    DateOnly OldestPriceDate,
    DateOnly NewestPriceDate,
    decimal MinimumPrice,
    int MinimumMarketplaceCount,
    int MinimumQuantity,
    int MaximumItemCount,
    bool RequiresPicture = true,
    HigherOrLowerTradesRequest? Trades = null);
