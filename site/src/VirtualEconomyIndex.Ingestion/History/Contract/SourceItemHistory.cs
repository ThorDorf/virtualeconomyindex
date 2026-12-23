namespace VirtualEconomyIndex.Ingestion.History.Contract;

/// <summary>What a source answers for one item.</summary>
/// <param name="SeriesByName">Every daily series in the answer, by market hash name.</param>
/// <param name="Outfit">For whom the item was made, when the same answer says so.</param>
public sealed record SourceItemHistory(IReadOnlyDictionary<string, IReadOnlyList<SourceDailyPoint>> SeriesByName, SourceItemOutfit? Outfit = null);

/// <summary>The hero who wears an item, and the set it belongs to.</summary>
/// <param name="Hero">The hero, for example <c>Sand King</c>.</param>
/// <param name="SetName">The set, or null for an item outside a set.</param>
/// <param name="SetParts">The names of every part of the set, this item included; empty outside a set.</param>
public sealed record SourceItemOutfit(string Hero, string? SetName, IReadOnlyList<string> SetParts);
