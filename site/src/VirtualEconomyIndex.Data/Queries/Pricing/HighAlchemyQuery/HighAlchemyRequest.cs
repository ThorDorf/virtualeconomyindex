#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="GameSlug">The slug of the game.</param>
/// <param name="RuneName">The name of the rune each cast uses up.</param>
/// <param name="VolumeSourceNames">The sources in <c>source_price_daily</c> whose volumes count.</param>
/// <param name="VolumeWindowDays">The days before today the trades are averaged over; a day without trades is not counted.</param>
public sealed record HighAlchemyRequest(string GameSlug, string RuneName, IReadOnlyList<string> VolumeSourceNames, int VolumeWindowDays);
