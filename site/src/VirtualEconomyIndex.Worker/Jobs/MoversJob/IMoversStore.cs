namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>The reads and writes of <see cref="MoversJob"/>.</summary>
public interface IMoversStore
{
    /// <summary>Every game, so that a game without eligible variants gets empty lists.</summary>
    Task<IReadOnlyList<MoversGame>> ReadGamesAsync(CancellationToken cancellationToken);

    /// <summary>Variants of the game with a reference price of at least the minimum, enough marketplaces and a liquidity score of at least the minimum.</summary>
    Task<IReadOnlyList<MoverCandidate>> ReadCandidatesAsync(short gameIdentifier, MoversRules rules, CancellationToken cancellationToken);

    /// <summary>The lowest and highest prices around both ends of every window. One row per variant; an end without prices is null.</summary>
    Task<IReadOnlyList<MoverPriceRanges>> ReadPriceRangesAsync(
        IReadOnlyList<int> variantIdentifiers,
        MoversSteadyPriceOptions steadyPrices,
        DateTime nowUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// In one transaction: replaces the rows of the list's game, window and direction unless they already equal the list. Any
    /// failure rolls back, so the previous snapshot stays. Returns true when rows were replaced.
    /// </summary>
    Task<bool> ReplaceAsync(MoversList list, DateTime calculatedAtUtc, CancellationToken cancellationToken);
}
