using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>
/// The ranking of task ING-032 step 3: <c>Gainers</c> are the <c>Movers:ListSize</c> highest positive changes, <c>Losers</c> the
/// lowest negative changes, ties by variant identifier; a zero or missing change is in neither list. <c>previous_price</c> is
/// <c>price ÷ (1 + change ÷ 100)</c> rounded to 4 decimals (a change of −100 percent or less has no previous price and is skipped).
/// Positions start at 1.
/// </summary>
internal static class MoversRanking
{
    public static List<MoversList> Rank(
        IReadOnlyList<short> gameIdentifiers,
        IReadOnlyList<MoverCandidate> candidates,
        IReadOnlyList<string> windowKeys,
        int listSize)
    {
        ArgumentNullException.ThrowIfNull(gameIdentifiers);
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(windowKeys);

        var byGame = candidates.ToLookup(candidate => candidate.GameIdentifier);
        var lists = new List<MoversList>();
        foreach (var game in gameIdentifiers)
        {
            foreach (var windowKey in windowKeys)
            {
                var changed = byGame[game]
                    .Select(candidate => (Candidate: candidate, Change: candidate.ChangeFor(windowKey)))
                    .Where(pair => pair.Change is { } change && change > -100m)
                    .Select(pair => (pair.Candidate, Change: pair.Change!.Value))
                    .ToList();

                var gainers = changed.Where(pair => pair.Change > 0m)
                    .OrderByDescending(pair => pair.Change).ThenBy(pair => pair.Candidate.VariantIdentifier);
                var losers = changed.Where(pair => pair.Change < 0m)
                    .OrderBy(pair => pair.Change).ThenBy(pair => pair.Candidate.VariantIdentifier);

                lists.Add(new MoversList(game, windowKey, MoversDirection.Gainers, ToEntries(gainers, listSize)));
                lists.Add(new MoversList(game, windowKey, MoversDirection.Losers, ToEntries(losers, listSize)));
            }
        }

        return lists;
    }

    public static decimal PreviousPrice(decimal price, decimal changePercent) =>
        Math.Round(price / (1m + (changePercent / 100m)), 4, MidpointRounding.AwayFromZero);

    private static List<MoverEntry> ToEntries(IEnumerable<(MoverCandidate Candidate, decimal Change)> ordered, int listSize) =>
        [.. ordered.Take(listSize).Select((pair, index) => new MoverEntry(
            checked((short)(index + 1)),
            pair.Candidate.VariantIdentifier,
            pair.Candidate.Price,
            PreviousPrice(pair.Candidate.Price, pair.Change),
            pair.Change))];
}
