namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>
/// What <see cref="MoversJob"/> keeps between steps of one run: the time stamped on every snapshot of the run, the last game
/// finished (games are walked in ascending order) and the counts so far.
/// </summary>
public sealed record MoversJobState(
    DateTime CalculatedAtUtc,
    short LastGameIdentifier,
    int GameCount,
    int SnapshotCount,
    int ReplacedSnapshotCount,
    int EntryCount);
