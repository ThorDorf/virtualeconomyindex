#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The movers list of one game, window and direction. <paramref name="CalculatedAtUtc"/> is null when the list is empty.</summary>
public sealed record MoversReadModel(
    MoversGameReadModel Game,
    string WindowKey,
    MoversDirection Direction,
    DateTime? CalculatedAtUtc,
    IReadOnlyList<MoversRowReadModel> Rows);
