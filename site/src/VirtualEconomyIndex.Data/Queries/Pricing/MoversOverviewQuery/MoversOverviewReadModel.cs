#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="Games">The games with at least one move, in the order of the game list.</param>
/// <param name="CalculatedAtUtc">When the newest list was calculated; null without any move.</param>
public sealed record MoversOverviewReadModel(IReadOnlyList<MoversOverviewGameReadModel> Games, DateTime? CalculatedAtUtc);
