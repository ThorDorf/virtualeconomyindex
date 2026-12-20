using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>
/// The pure part of <see cref="MoversJob"/>: which variants are eligible and how they rank (task ING-032 steps 2 and 3).
/// </summary>
public static class MoversSelector
{
    private const int PreviousPriceDecimals = 4;

    /// <summary>
    /// The entries of one direction for one window: eligible variants only, the <c>ListSize</c> largest positive changes for
    /// <see cref="MoversDirection.Gainers"/> or the <c>ListSize</c> smallest negative changes for <see cref="MoversDirection.Losers"/>,
    /// ties by variant identifier. A change of zero is in neither list.
    /// </summary>
    public static IReadOnlyList<MoversEntry> Select(
        IEnumerable<MoversCandidate> candidates,
        string windowKey,
        MoversDirection direction,
        MoversJobOptions options)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(options);

        var eligible = candidates
            .Where(candidate => IsEligible(candidate, options))
            .Select(candidate => (Candidate: candidate, Change: candidate.ChangeFor(windowKey)))
            .Where(pair => pair.Change is { } change && DividesBy(change) && (direction == MoversDirection.Gainers ? change > 0m : change < 0m))
            .Select(pair => (pair.Candidate, Change: pair.Change!.Value));

        var ordered = direction == MoversDirection.Gainers
            ? eligible.OrderByDescending(pair => pair.Change)
            : eligible.OrderBy(pair => pair.Change);

        var entries = new List<MoversEntry>();
        foreach (var (candidate, change) in ordered.ThenBy(pair => pair.Candidate.VariantIdentifier).Take(options.ListSize))
        {
            entries.Add(new MoversEntry(
                (short)(entries.Count + 1),
                candidate.VariantIdentifier,
                candidate.Price,
                PreviousPrice(candidate.Price, change),
                change));
        }

        return entries;
    }

    /// <summary>The price before the change: <c>price ÷ (1 + change ÷ 100)</c>, rounded to 4 decimals.</summary>
    public static decimal PreviousPrice(decimal price, decimal changePercent)
    {
        return Math.Round(price / (1m + (changePercent / 100m)), PreviousPriceDecimals, MidpointRounding.AwayFromZero);
    }

    private static bool IsEligible(MoversCandidate candidate, MoversJobOptions options)
    {
        return candidate.Price >= options.MinimumPrice
            && candidate.MarketplaceCount >= options.MinimumMarketplaces
            && candidate.LiquidityScore is { } liquidityScore
            && liquidityScore >= options.MinimumLiquidityScore;
    }

    /// <summary>A change of -100 percent or less has no price before it; such a row cannot be a real change and is left out.</summary>
    private static bool DividesBy(decimal changePercent) => 1m + (changePercent / 100m) > 0m;
}
