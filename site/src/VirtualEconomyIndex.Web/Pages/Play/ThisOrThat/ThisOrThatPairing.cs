namespace VirtualEconomyIndex.Web.Pages.Play.ThisOrThat;

/// <summary>An item that can be paired.</summary>
public sealed record ThisOrThatCandidate(int VariantIdentifier, string Group, decimal Price, int SaleCount);

/// <summary>
/// Draws the pairs of one day: two items for nearly the same money of which one is clearly sold more often, if possible of
/// two games. A round goes from cheap to dear, and no game wins again and again, or its name would be the answer. The same items and the same seed always give the same pairs.
/// </summary>
public static class ThisOrThatPairing
{
    /// <summary>At most <paramref name="roundCount"/> rounds of exactly <paramref name="questionCount"/> pairs; a round that cannot be filled is left out.</summary>
    public static IReadOnlyList<IReadOnlyList<(ThisOrThatCandidate First, ThisOrThatCandidate Second)>> Draw(
        IReadOnlyList<ThisOrThatCandidate> candidates,
        ulong seed,
        int roundCount,
        int questionCount,
        decimal maximumPriceRatio,
        decimal minimumSaleCountRatio,
        decimal maximumSaleCountRatio)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        var byPrice = candidates.OrderBy(candidate => candidate.Price).ThenBy(candidate => candidate.VariantIdentifier).ToList();
        var used = new HashSet<int>();
        var rounds = new List<IReadOnlyList<(ThisOrThatCandidate First, ThisOrThatCandidate Second)>>();
        for (var round = 0; round < roundCount; round++)
        {
            var pairs = new List<(ThisOrThatCandidate First, ThisOrThatCandidate Second)>(questionCount);
            for (var question = 0; question < questionCount; question++)
            {
                // Every question has its own part of the prices, so the money at stake rises from question to question.
                var start = byPrice.Count * question / questionCount;
                var end = byPrice.Count * (question + 1) / questionCount;
                var drawnOfGroup = pairs.SelectMany(pair => new[] { pair.First, pair.Second }).CountBy(candidate => candidate.Group).ToDictionary();
                var wins = pairs
                    .Where(pair => pair.First.Group != pair.Second.Group)
                    .SelectMany(pair => new[] { (Winner(pair.First, pair.Second).Group, Points: 1), (Loser(pair.First, pair.Second).Group, Points: -1) })
                    .GroupBy(entry => entry.Group, entry => entry.Points)
                    .ToDictionary(group => group.Key, group => group.Sum());
                var order = Mix(seed + (ulong)((round * questionCount) + question));
                if (FindPair(byPrice.GetRange(start, end - start), drawnOfGroup, wins, order) is not { } pair)
                {
                    break;
                }

                used.Add(pair.First.VariantIdentifier);
                used.Add(pair.Second.VariantIdentifier);
                pairs.Add(pair);
            }

            if (pairs.Count == questionCount)
            {
                rounds.Add(pairs);
            }
        }

        return rounds;

        (ThisOrThatCandidate First, ThisOrThatCandidate Second)? FindPair(List<ThisOrThatCandidate> part, Dictionary<string, int> drawnOfGroup, Dictionary<string, int> wins, ulong order)
        {
            var free = part
                .Where(candidate => !used.Contains(candidate.VariantIdentifier))
                .OrderBy(candidate => drawnOfGroup.GetValueOrDefault(candidate.Group))
                .ThenBy(candidate => Mix(order ^ (uint)candidate.VariantIdentifier))
                .ToList();
            (ThisOrThatCandidate First, ThisOrThatCandidate Second)? ofOneGame = null;
            (ThisOrThatCandidate First, ThisOrThatCandidate Second)? ofFrequentWinner = null;
            foreach (var first in free)
            {
                foreach (var second in free.Where(second => Fits(first, second)))
                {
                    // Which of the two comes first must not say anything about the answer.
                    var pair = (order & 1) == 0 ? (first, second) : (second, first);
                    if (first.Group == second.Group)
                    {
                        ofOneGame ??= pair;
                    }
                    else if (wins.GetValueOrDefault(Winner(first, second).Group) > 0)
                    {
                        ofFrequentWinner ??= pair;
                    }
                    else
                    {
                        return pair;
                    }
                }
            }

            return ofOneGame ?? ofFrequentWinner;
        }

        static ThisOrThatCandidate Winner(ThisOrThatCandidate first, ThisOrThatCandidate second) => first.SaleCount > second.SaleCount ? first : second;

        static ThisOrThatCandidate Loser(ThisOrThatCandidate first, ThisOrThatCandidate second) => first.SaleCount > second.SaleCount ? second : first;

        bool Fits(ThisOrThatCandidate first, ThisOrThatCandidate second) =>
            first.VariantIdentifier != second.VariantIdentifier
            && Math.Max(first.Price, second.Price) <= Math.Min(first.Price, second.Price) * maximumPriceRatio
            && Math.Max(first.SaleCount, second.SaleCount) >= Math.Min(first.SaleCount, second.SaleCount) * minimumSaleCountRatio
            && Math.Max(first.SaleCount, second.SaleCount) <= Math.Min(first.SaleCount, second.SaleCount) * maximumSaleCountRatio;
    }

    /// <summary>The finalising step of SplitMix64. The framework promises no stable order for its own random numbers and hash codes.</summary>
    private static ulong Mix(ulong value)
    {
        value += 0x9E3779B97F4A7C15UL;
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
        return value ^ (value >> 31);
    }
}
