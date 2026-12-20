using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>The database reads and writes of <see cref="MoversJob"/> (rule 4: set-based SQL through <c>MySqlDataSource</c>).</summary>
public interface IMoversStore
{
    /// <summary>Every game, in ascending order.</summary>
    Task<IReadOnlyList<short>> ReadGameIdentifiersAsync(CancellationToken cancellationToken);

    /// <summary>The <c>reference_prices</c> rows with a price, for the variants of a game.</summary>
    Task<IReadOnlyList<MoversCandidate>> ReadCandidatesAsync(short gameIdentifier, CancellationToken cancellationToken);

    /// <summary>
    /// In one transaction: replaces the rows of <c>(game, window, direction)</c> with <paramref name="entries"/>, all stamped
    /// <paramref name="calculatedAtUtc"/>. Any failure rolls back, so the previous snapshot stays. When the stored rows already
    /// equal the new ones, nothing is written. Returns whether rows were replaced.
    /// </summary>
    Task<bool> ReplaceSnapshotAsync(
        short gameIdentifier,
        string windowKey,
        MoversDirection direction,
        IReadOnlyList<MoversEntry> entries,
        DateTime calculatedAtUtc,
        CancellationToken cancellationToken);
}
