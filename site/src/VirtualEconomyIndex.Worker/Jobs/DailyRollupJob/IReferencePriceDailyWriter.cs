namespace VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;

/// <summary>Writes <c>reference_price_daily</c> for one day; <see cref="DailyRollupRecomputer"/> calls it after the daily rollup writer.</summary>
public interface IReferencePriceDailyWriter
{
    /// <summary>
    /// Upserts one row per variant with a price for <paramref name="priceDate"/> (data model section 2.2). Running it twice leaves
    /// the same rows.
    /// </summary>
    /// <param name="priceDate">The calendar day in Coordinated Universal Time.</param>
    /// <param name="isToday">True when the day is the current day: only then is <c>listed_value</c> taken from <c>reference_prices</c>.</param>
    /// <param name="cancellationToken">Cancels the statement.</param>
    /// <returns>The number of rows MySQL reports as affected.</returns>
    Task<int> UpsertAsync(DateOnly priceDate, bool isToday, CancellationToken cancellationToken);
}
