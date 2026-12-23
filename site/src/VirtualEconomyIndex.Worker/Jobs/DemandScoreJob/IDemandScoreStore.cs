namespace VirtualEconomyIndex.Worker.Jobs.DemandScoreJob;

/// <summary>The database side of <see cref="DemandScoreJob"/>; faked in the unit tests.</summary>
public interface IDemandScoreStore
{
    /// <summary>The identifiers of every game, ascending.</summary>
    Task<IReadOnlyList<int>> GetGameIdentifiersAsync(CancellationToken cancellationToken);

    /// <summary>Reads the inputs of one game, one set-based statement per input.</summary>
    Task<DemandScoreGameInputs> ReadInputsAsync(int gameIdentifier, DateOnly today, int windowDays, CancellationToken cancellationToken);

    /// <summary>
    /// Writes the scores of one game, and the fixed release priority of its other tiered page types, in one transaction.
    /// A null <paramref name="gameIdentifier"/> stands for the pages that belong to no game (marketplace pages).
    /// </summary>
    Task WriteAsync(
        int? gameIdentifier,
        DateTime calculatedAtUtc,
        IReadOnlyList<DemandScoreRow> rows,
        IReadOnlyDictionary<string, int> fixedPriorities,
        int batchSize,
        CancellationToken cancellationToken);
}
