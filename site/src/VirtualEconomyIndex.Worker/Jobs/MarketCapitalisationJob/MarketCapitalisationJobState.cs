namespace VirtualEconomyIndex.Worker.Jobs.MarketCapitalisationJob;

/// <summary>
/// What <see cref="MarketCapitalisationJob"/> keeps between steps of one run: the hour of the run, the last game finished
/// (games are walked in ascending order), whether yesterday's daily rollup was recomputed in this run, and the counts so far.
/// </summary>
public sealed record MarketCapitalisationJobState(
    DateTime SnapshotAtUtc,
    short LastGameIdentifier,
    bool RecomputedYesterday,
    int GameCount,
    int HourlyRowCount,
    int DailyCloseRowCount);
