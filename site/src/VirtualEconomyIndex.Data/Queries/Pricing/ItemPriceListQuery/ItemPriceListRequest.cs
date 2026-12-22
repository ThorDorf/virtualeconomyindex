#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Which items a price list holds and how their trades and changes are measured.</summary>
/// <param name="GameSlug">The game.</param>
/// <param name="ListSlug">The name of the list, part of the cache key.</param>
/// <param name="ItemNames">The names of the listed items as in the catalogue; empty for the most traded items of the game.</param>
/// <param name="MaximumItems">The most rows returned.</param>
/// <param name="VolumeSourceNames">The sources in <c>source_price_daily</c> whose volumes count.</param>
/// <param name="VolumeWindowDays">The days the trades are averaged over.</param>
/// <param name="MinimumTradedDays">The days of the window an item needs trades on. With fewer it is not among the most traded, and a named item shows no trades instead of a figure that is too low.</param>
/// <param name="ChangeToleranceDays">How far from the wanted day a close may be to stand for it.</param>
/// <param name="ChangeWindowDays">The days of the long price change and of the closes: a year, or less for a game with less history.</param>
/// <param name="ChartItemCount">The number of rows of a list without named items that carry their closes: the first ones with prices for the whole window.</param>
public sealed record ItemPriceListRequest(
    string GameSlug,
    string ListSlug,
    IReadOnlyList<string> ItemNames,
    int MaximumItems,
    IReadOnlyList<string> VolumeSourceNames,
    int VolumeWindowDays,
    int MinimumTradedDays,
    int ChangeToleranceDays,
    int ChangeWindowDays,
    int ChartItemCount);
