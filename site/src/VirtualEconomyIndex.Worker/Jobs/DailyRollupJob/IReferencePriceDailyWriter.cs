namespace VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;

/// <summary>Writes <c>reference_price_daily</c> for one day; <see cref="DailyRollupRecomputer"/> calls it after the daily rollup writer.</summary>
public interface IReferencePriceDailyWriter
{
    /// <summary>The highest variant identifier there is, or 0 when there are no variants.</summary>
    Task<int> ReadLastVariantAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Upserts one row per variant of the range with a price for <paramref name="priceDate"/> (data model section 2.2). Running it twice leaves
    /// the same rows.
    /// </summary>
    /// <param name="priceDate">The calendar day in Coordinated Universal Time.</param>
    /// <param name="isToday">True when the day is the current day: only then is <c>listed_value</c> taken from <c>reference_prices</c>.</param>
    /// <param name="firstVariant">The first variant identifier of the range.</param>
    /// <param name="lastVariant">The last variant identifier of the range, included.</param>
    /// <param name="cancellationToken">Cancels the statement.</param>
    /// <returns>The number of rows MySQL reports as affected.</returns>
    Task<int> UpsertAsync(DateOnly priceDate, bool isToday, int firstVariant, int lastVariant, CancellationToken cancellationToken);
}
