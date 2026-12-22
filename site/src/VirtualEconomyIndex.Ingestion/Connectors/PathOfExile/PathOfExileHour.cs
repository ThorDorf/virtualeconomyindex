namespace VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;

/// <summary>The trades of one league in one full hour, by item identifier (without the leading <c>Metadata/Items/</c>).</summary>
public sealed record PathOfExileHour(DateTime StartsAtUtc, IReadOnlyDictionary<string, PathOfExileTrades> Items);

/// <param name="Price">The average price in the reference currency, weighted by the traded amounts.</param>
/// <param name="Volume">How many of the item changed hands, for whichever currency.</param>
public sealed record PathOfExileTrades(decimal Price, long Volume);
