#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>The change of the game's first live index since the update (<c>index_value_before</c> to the current value).</summary>
public sealed record UpdatePageIndexEffectReadModel(
    string IndexSlug,
    string IndexName,
    decimal ValueBefore,
    decimal CurrentValue,
    decimal? ChangePercent);
