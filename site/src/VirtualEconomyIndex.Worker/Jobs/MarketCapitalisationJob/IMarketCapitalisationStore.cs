using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Worker.Jobs.MarketCapitalisationJob;

/// <summary>The database reads and writes of <see cref="MarketCapitalisationJob"/> (rule 4: set-based SQL through <c>MySqlDataSource</c>).</summary>
public interface IMarketCapitalisationStore
{
    /// <summary>Every game, in ascending order.</summary>
    Task<IReadOnlyList<short>> ReadGameIdentifiersAsync(int minimumMarketplaces, CancellationToken cancellationToken);

    /// <summary>The item classes, categories and variants of a game.</summary>
    Task<CapitalisationCatalogue> ReadCatalogueAsync(short gameIdentifier, CancellationToken cancellationToken);

    /// <summary>The current <c>reference_prices</c> with a price, by variant, for the variants of a game.</summary>
    Task<IReadOnlyDictionary<int, CapitalisationPrice>> ReadCurrentPricesAsync(short gameIdentifier, CancellationToken cancellationToken);

    /// <summary>The <c>reference_price_daily</c> closes of one date, by variant, for the variants of a game.</summary>
    Task<IReadOnlyDictionary<int, CapitalisationPrice>> ReadDailyClosesAsync(short gameIdentifier, DateOnly priceDate, CancellationToken cancellationToken);

    /// <summary>
    /// The <c>reference_price_daily.total_quantity</c> of every day from <paramref name="fromDate"/> to
    /// <paramref name="toDate"/>, both included, by variant, for the variants of a game.
    /// </summary>
    Task<IReadOnlyDictionary<int, IReadOnlyList<int>>> ReadDailyListingTotalsAsync(
        short gameIdentifier,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken);

    /// <summary>Whether the <c>Game</c> row of the game at <paramref name="snapshotAtUtc"/> exists and is a daily close.</summary>
    Task<bool> DailyCloseExistsAsync(short gameIdentifier, DateTime snapshotAtUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Upserts hourly rows by primary key. A row that is already a daily close is left as it is: a daily close and an hourly row
    /// of hour 00:00 share one primary key, and the daily close wins.
    /// </summary>
    Task UpsertHourlyAsync(IReadOnlyList<MarketCapitalisationSnapshot> rows, CancellationToken cancellationToken);

    /// <summary>
    /// Writes daily close rows. A row that is already a daily close is left as it is; an hourly row with the same key becomes the
    /// daily close.
    /// </summary>
    Task UpsertDailyCloseAsync(IReadOnlyList<MarketCapitalisationSnapshot> rows, CancellationToken cancellationToken);
}
