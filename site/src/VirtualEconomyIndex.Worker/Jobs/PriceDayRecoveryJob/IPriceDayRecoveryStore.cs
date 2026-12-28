using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

namespace VirtualEconomyIndex.Worker.Jobs.PriceDayRecoveryJob;

/// <summary>The database reads and writes of <see cref="PriceDayRecoveryJob"/>.</summary>
public interface IPriceDayRecoveryStore
{
    Task<int> ReadLastVariantAsync(CancellationToken cancellationToken);

    /// <summary>The marketplaces that were read between the two moments.</summary>
    Task<IReadOnlyList<short>> ReadActiveMarketplacesAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);

    /// <summary>
    /// The asks that stood at <paramref name="momentUtc"/>: the last observation of each variant and marketplace before it, unless that
    /// says that nothing was for sale. An observation is stored only when something changed, so the last one held until the next.
    /// </summary>
    Task<IReadOnlyList<ReferencePriceAskRow>> ReadAsksAtAsync(
        DateTime momentUtc, IReadOnlyList<short> marketplaces, int firstVariant, int lastVariant, CancellationToken cancellationToken);

    /// <summary>Writes the prices as those of the hour. An hour that already has a price keeps it, and an item for which the site has no price now gets none.</summary>
    Task<int> InsertHourlyPricesAsync(DateTime bucketStartUtc, IReadOnlyList<ReferencePriceRow> prices, CancellationToken cancellationToken);
}
