using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Worker.Jobs.MarketCapitalisationJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.MarketCapitalisationJob;

/// <summary>Serves one catalogue per game from memory and records every read range and every written row.</summary>
internal sealed class FakeMarketCapitalisationStore : IMarketCapitalisationStore
{
    public Dictionary<short, CapitalisationCatalogue> Catalogues { get; } = [];

    public Dictionary<int, CapitalisationPrice> CurrentPrices { get; } = [];

    public Dictionary<int, CapitalisationPrice> YesterdayCloses { get; } = [];

    public Dictionary<int, IReadOnlyList<int>> ListingTotals { get; } = [];

    public HashSet<short> GamesWithDailyClose { get; } = [];

    public List<string> CallLog { get; } = [];

    public List<(DateOnly FromDate, DateOnly ToDate)> ListingTotalRanges { get; } = [];

    public List<DateOnly> DailyCloseReadDates { get; } = [];

    public List<MarketCapitalisationSnapshot> HourlyRows { get; } = [];

    public List<MarketCapitalisationSnapshot> DailyCloseRows { get; } = [];

    public Task<IReadOnlyList<short>> ReadGameIdentifiersAsync(int minimumMarketplaces, CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<short>>([.. Catalogues.Keys.Order()]);
    }

    public Task<CapitalisationCatalogue> ReadCatalogueAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        return Task.FromResult(Catalogues[gameIdentifier]);
    }

    public Task<IReadOnlyDictionary<int, CapitalisationPrice>> ReadCurrentPricesAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        CallLog.Add($"current prices of game {gameIdentifier}");
        return Task.FromResult<IReadOnlyDictionary<int, CapitalisationPrice>>(CurrentPrices);
    }

    public Task<IReadOnlyDictionary<int, CapitalisationPrice>> ReadDailyClosesAsync(short gameIdentifier, DateOnly priceDate, CancellationToken cancellationToken)
    {
        CallLog.Add($"daily closes of game {gameIdentifier} on {priceDate:yyyy-MM-dd}");
        DailyCloseReadDates.Add(priceDate);
        return Task.FromResult<IReadOnlyDictionary<int, CapitalisationPrice>>(YesterdayCloses);
    }

    public Task<IReadOnlyDictionary<int, IReadOnlyList<int>>> ReadDailyListingTotalsAsync(
        short gameIdentifier,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken)
    {
        ListingTotalRanges.Add((fromDate, toDate));
        return Task.FromResult<IReadOnlyDictionary<int, IReadOnlyList<int>>>(ListingTotals);
    }

    public Task<bool> DailyCloseExistsAsync(short gameIdentifier, DateTime snapshotAtUtc, CancellationToken cancellationToken)
    {
        return Task.FromResult(GamesWithDailyClose.Contains(gameIdentifier));
    }

    public Task UpsertHourlyAsync(IReadOnlyList<MarketCapitalisationSnapshot> rows, CancellationToken cancellationToken)
    {
        CallLog.Add("hourly upsert");
        HourlyRows.AddRange(rows);
        return Task.CompletedTask;
    }

    public Task UpsertDailyCloseAsync(IReadOnlyList<MarketCapitalisationSnapshot> rows, CancellationToken cancellationToken)
    {
        CallLog.Add("daily close upsert");
        DailyCloseRows.AddRange(rows);
        return Task.CompletedTask;
    }
}
