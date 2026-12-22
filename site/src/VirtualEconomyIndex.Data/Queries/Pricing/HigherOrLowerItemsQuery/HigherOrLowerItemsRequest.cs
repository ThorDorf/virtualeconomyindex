#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="GameSlug">The slug of the game, such as <c>cs2</c>.</param>
/// <param name="OldestPriceDate">The oldest day whose closing prices may be used.</param>
/// <param name="NewestPriceDate">The newest day whose closing prices may be used; it must be over, so its prices no longer change.</param>
/// <param name="MinimumPrice">The lowest closing price of an item, in United States dollars.</param>
/// <param name="MinimumMarketplaceCount">The lowest number of marketplaces behind the closing price.</param>
/// <param name="MinimumQuantity">The lowest number of listed units behind the closing price.</param>
/// <param name="MaximumItemCount">The number of items to read.</param>
public sealed record HigherOrLowerItemsRequest(
    string GameSlug,
    DateOnly OldestPriceDate,
    DateOnly NewestPriceDate,
    decimal MinimumPrice,
    int MinimumMarketplaceCount,
    int MinimumQuantity,
    int MaximumItemCount);
