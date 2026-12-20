using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Worker.Jobs.MoversJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.MoversJob;

/// <summary>Serves candidates per game from memory and records every replaced snapshot.</summary>
internal sealed class FakeMoversStore : IMoversStore
{
    public Dictionary<short, List<MoversCandidate>> Candidates { get; } = [];

    public List<(short Game, string Window, MoversDirection Direction, IReadOnlyList<MoversEntry> Entries, DateTime CalculatedAtUtc)> Replaced { get; } = [];

    public List<short> CandidateReads { get; } = [];

    /// <summary>When set, the replacement of this window and direction throws.</summary>
    public (string Window, MoversDirection Direction)? FailAt { get; set; }

    public Action? AfterReplace { get; set; }

    public Task<IReadOnlyList<short>> ReadGameIdentifiersAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<short>>([.. Candidates.Keys.Order()]);
    }

    public Task<IReadOnlyList<MoversCandidate>> ReadCandidatesAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        CandidateReads.Add(gameIdentifier);
        return Task.FromResult<IReadOnlyList<MoversCandidate>>(Candidates[gameIdentifier]);
    }

    public Task<bool> ReplaceSnapshotAsync(
        short gameIdentifier,
        string windowKey,
        MoversDirection direction,
        IReadOnlyList<MoversEntry> entries,
        DateTime calculatedAtUtc,
        CancellationToken cancellationToken)
    {
        if (FailAt is { } failAt && failAt.Window == windowKey && failAt.Direction == direction)
        {
            throw new InvalidOperationException("Forced failure.");
        }

        Replaced.Add((gameIdentifier, windowKey, direction, entries, calculatedAtUtc));
        AfterReplace?.Invoke();
        return Task.FromResult(true);
    }
}
