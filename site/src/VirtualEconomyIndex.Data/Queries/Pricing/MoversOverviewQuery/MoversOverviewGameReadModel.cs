#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="Slug">The slug of the game.</param>
/// <param name="Name">The full name of the game.</param>
/// <param name="NativeCurrencyCode">The code of the game's own currency when its prices are in that (decision URL-3), otherwise null.</param>
/// <param name="Gainers">The largest rises first.</param>
/// <param name="Losers">The largest falls first.</param>
public sealed record MoversOverviewGameReadModel(
    string Slug,
    string Name,
    string? NativeCurrencyCode,
    IReadOnlyList<MoversOverviewItemReadModel> Gainers,
    IReadOnlyList<MoversOverviewItemReadModel> Losers);
