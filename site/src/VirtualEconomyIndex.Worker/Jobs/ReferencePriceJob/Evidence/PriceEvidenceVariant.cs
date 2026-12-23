namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.Evidence;

/// <summary>What <see cref="PriceEvidenceFilter"/> knows of a variant before the new price is written.</summary>
/// <param name="GameSlug">The game.</param>
/// <param name="MarketHashName">The name on the marketplaces; a game with its own exchange has none.</param>
/// <param name="StoredPrice">The price of the previous calculation.</param>
public sealed record PriceEvidenceVariant(string GameSlug, string? MarketHashName, decimal? StoredPrice);
