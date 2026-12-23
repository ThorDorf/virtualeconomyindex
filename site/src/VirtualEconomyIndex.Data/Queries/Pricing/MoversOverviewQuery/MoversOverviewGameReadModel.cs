#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="Slug">The slug of the game.</param>
/// <param name="Name">The full name of the game.</param>
/// <param name="NativeCurrencyCode">The code of the game's own currency when its prices are in that (decision URL-3), otherwise null.</param>
/// <param name="WindowKey">The window of the moves, one of <c>MoversWindowKeys</c>: 24 hours, or 7 days for a game without a move in 24 hours.</param>
/// <param name="Gainers">The largest rises first.</param>
/// <param name="Losers">The largest falls first.</param>
/// <param name="WallItems">
/// Rising and falling items by descending market value: the value traded in 24 hours in a game with a currency of its own, whose
/// prices come from its own exchange, and the listed value in every other game. The two are never compared with each other.
/// </param>
public sealed record MoversOverviewGameReadModel(
    string Slug,
    string Name,
    string? NativeCurrencyCode,
    string WindowKey,
    IReadOnlyList<MoversOverviewItemReadModel> Gainers,
    IReadOnlyList<MoversOverviewItemReadModel> Losers,
    IReadOnlyList<MoversOverviewItemReadModel> WallItems);
