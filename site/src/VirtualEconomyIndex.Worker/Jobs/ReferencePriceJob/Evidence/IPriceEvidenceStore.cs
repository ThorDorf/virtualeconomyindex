namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.Evidence;

/// <summary>The reads of <see cref="PriceEvidenceFilter"/>.</summary>
public interface IPriceEvidenceStore
{
    /// <summary>The variants from <paramref name="firstVariantIdentifier"/> to <paramref name="lastVariantIdentifier"/>.</summary>
    Task<IReadOnlyDictionary<int, PriceEvidenceVariant>> ReadVariantsAsync(int firstVariantIdentifier, int lastVariantIdentifier, CancellationToken cancellationToken);

    /// <summary>The average price of the sales since <paramref name="sinceDate"/>; a variant without sales is left out.</summary>
    Task<IReadOnlyDictionary<int, decimal>> ReadAverageSalesAsync(IReadOnlyCollection<int> variantIdentifiers, DateOnly sinceDate, CancellationToken cancellationToken);

    /// <summary>The median price of the sales of the last 90 days, by variant, for the variants of the range with at least <paramref name="minimumSales"/> sales.</summary>
    Task<IReadOnlyDictionary<int, decimal>> ReadMedianSalesAsync(int firstVariantIdentifier, int lastVariantIdentifier, int minimumSales, CancellationToken cancellationToken);

    /// <summary>The cheapest current ask of every variant of the game whose market name starts with <paramref name="nameStart"/>, by market name.</summary>
    Task<IReadOnlyDictionary<string, decimal>> ReadCheapestAsksAsync(string gameSlug, string nameStart, DateTime sinceUtc, CancellationToken cancellationToken);

    /// <summary>The lowest ask of the marketplace at that moment: the newest one observed until then. Null when there was none.</summary>
    Task<decimal?> ReadAskAtAsync(int variantIdentifier, short marketplaceIdentifier, DateTime atUtc, CancellationToken cancellationToken);
}
