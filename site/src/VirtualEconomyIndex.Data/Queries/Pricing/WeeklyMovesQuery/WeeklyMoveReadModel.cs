#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="GameSlug">The game.</param>
/// <param name="GameName">Its short name.</param>
/// <param name="CurrencyCode">US dollars, or the own currency of the game.</param>
/// <param name="ItemName">The item name.</param>
/// <param name="VersionLabel">The version that moved when the item has more than one, otherwise null.</param>
/// <param name="PagePath">The page that shows this price: that of the version, the item or the case.</param>
/// <param name="ImageSourceUrl">A picture of the item itself, never one of our drawings.</param>
/// <param name="Direction">Up or down.</param>
/// <param name="Price">The price now.</param>
/// <param name="ChangePercent">The change in 7 days.</param>
/// <param name="ListedValue">The money in all its offers, in the same currency: how much of the market it is.</param>
public sealed record WeeklyMoveReadModel(
    string GameSlug,
    string GameName,
    string CurrencyCode,
    string ItemName,
    string? VersionLabel,
    string PagePath,
    string ImageSourceUrl,
    MoversDirection Direction,
    decimal Price,
    decimal ChangePercent,
    decimal ListedValue);
