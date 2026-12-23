using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Worker.Jobs.RuneScapeHistoryImportJob;

/// <summary>
/// The guide price of the Grand Exchange for the days before the first published trade. The game works it out from the trades, so for
/// an item that is traded every day it is within a few percent of them. For a rare one it stands still for months while the trades
/// move, and such a price would be a wrong history: it is left out.
/// </summary>
internal static class GuidePriceHistory
{
    /// <summary>The guide prices before the first trade, or nothing when they do not follow the trades of the days both have.</summary>
    public static IReadOnlyList<SourceDailyPoint> BeforeTrades(
        IReadOnlyList<SourceDailyPoint> trades, IReadOnlyList<SourceDailyPoint> guide, DateOnly firstDay, RuneScapeHistoryImportJobOptions options)
    {
        ArgumentNullException.ThrowIfNull(trades);
        ArgumentNullException.ThrowIfNull(guide);
        ArgumentNullException.ThrowIfNull(options);

        var recent = guide.Where(point => point.Date >= firstDay && point.Price > 0m).OrderBy(point => point.Date).ToList();
        if (trades.Count == 0 || recent.Count == 0)
        {
            return [];
        }

        var changedDays = recent.Zip(recent.Skip(1), (day, next) => day.Price != next.Price).Count(hasChanged => hasChanged);
        var tradePrices = trades.Where(point => point.Price > 0m).ToDictionary(point => point.Date, point => point.Price);
        var deviations = recent
            .Where(point => tradePrices.ContainsKey(point.Date))
            .Select(point => Math.Abs((point.Price / tradePrices[point.Date]) - 1m) * 100m)
            .Order()
            .ToList();
        var followsTrades = changedDays * 100 >= recent.Count * options.MinimumGuideChangedDaysPercent
            && deviations.Count >= options.MinimumGuideOverlapDays
            && deviations[deviations.Count / 2] <= options.MaximumGuideDeviationPercent;
        var firstTrade = trades.Min(point => point.Date);
        return followsTrades ? [.. recent.Where(point => point.Date < firstTrade)] : [];
    }
}
