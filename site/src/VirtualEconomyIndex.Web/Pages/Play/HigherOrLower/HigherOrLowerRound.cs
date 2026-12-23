using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>
/// The order of the items of one round. The same items and the same seed always give the same order, on every server and
/// after every restart, so nothing has to be stored: question n asks whether item n + 1 costs more or less than item n.
/// </summary>
public static class HigherOrLowerRound
{
    /// <summary>The seed of the daily round of one day (<paramref name="freeGameNumber"/> 0) or of one free game on the prices of that day.</summary>
    public static ulong CreateSeed(DateOnly priceDate, int freeGameNumber) =>
        ((ulong)(uint)freeGameNumber << 32) | (uint)priceDate.DayNumber;

    /// <summary>
    /// Draws at most <paramref name="questionCount"/> + 1 items. The first one has a price from the middle half. Every next one is
    /// chosen by <paramref name="difficulty"/>: dearer or cheaper as the seed says, and by a smaller step each time. Among the
    /// items that fit equally well, one of the top-level category drawn least so far comes first, because the dearest items of a
    /// game are often all of one kind. The list is shorter when no further item differs enough.
    /// </summary>
    public static IReadOnlyList<HigherOrLowerItemReadModel> Draw(
        IReadOnlyList<HigherOrLowerItemReadModel> items,
        ulong seed,
        int questionCount,
        HigherOrLowerDifficulty difficulty)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(difficulty);
        ArgumentOutOfRangeException.ThrowIfLessThan(questionCount, 1);

        var remaining = items
            .OrderBy(item => Mix(Mix(seed) ^ (uint)item.VariantIdentifier))
            .ThenBy(item => item.VariantIdentifier)
            .ToList();
        var drawn = new List<HigherOrLowerItemReadModel>(questionCount + 1);
        var sameAnswers = 0;
        var lastWasDearer = false;

        while (remaining.Count > 0 && drawn.Count <= questionCount)
        {
            int position;
            if (drawn.Count == 0)
            {
                position = FindFirst(remaining);
            }
            else
            {
                var wantsDearer = sameAnswers >= difficulty.SameAnswerAtMost
                    ? !lastWasDearer
                    : (Mix(Mix(seed ^ (uint)drawn[0].VariantIdentifier) + (ulong)drawn.Count) & 1) == 0;
                var progress = questionCount == 1 ? 0m : (drawn.Count - 1m) / (questionCount - 1m);
                position = FindNext(remaining, drawn, difficulty, progress, wantsDearer);
            }

            if (position < 0)
            {
                break;
            }

            var next = remaining[position];
            if (drawn.Count > 0)
            {
                var isDearer = next.ClosePrice > drawn[^1].ClosePrice;
                sameAnswers = isDearer == lastWasDearer ? sameAnswers + 1 : 1;
                lastWasDearer = isDearer;
            }

            drawn.Add(next);
            remaining.RemoveAt(position);
        }

        return drawn;
    }

    /// <summary>From the middle half of the prices, so that the second item can be dearer as well as cheaper.</summary>
    private static int FindFirst(List<HigherOrLowerItemReadModel> remaining)
    {
        var prices = remaining.Select(item => item.ClosePrice).Order().ToList();
        var (lowest, highest) = (prices[prices.Count / 4], prices[prices.Count * 3 / 4]);
        return remaining.FindIndex(item => item.ClosePrice >= lowest && item.ClosePrice <= highest);
    }

    private static int FindNext(
        List<HigherOrLowerItemReadModel> remaining,
        List<HigherOrLowerItemReadModel> drawn,
        HigherOrLowerDifficulty difficulty,
        decimal progress,
        bool wantsDearer)
    {
        var price = drawn[^1].ClosePrice;
        var minimumRatio = Between(difficulty.FirstMinimumRatio, difficulty.LastMinimumRatio, progress);
        var maximumRatio = Between(difficulty.FirstMaximumRatio, difficulty.LastMaximumRatio, progress);
        var drawnOfCategory = drawn.CountBy(CategoryOf).ToDictionary();
        var candidates = remaining
            .Select((item, position) => (Item: item, Position: position, Ratio: RatioOf(item.ClosePrice, price)))
            .Where(candidate => candidate.Ratio >= difficulty.LastMinimumRatio)
            .OrderBy(candidate => MissesOf(candidate.Item.ClosePrice, candidate.Ratio))
            .ThenBy(candidate => drawnOfCategory.GetValueOrDefault(CategoryOf(candidate.Item)))
            .ThenBy(candidate => candidate.Position)
            .Select(candidate => (int?)candidate.Position);
        return candidates.FirstOrDefault() ?? -1;

        // First the step, then the direction: a pair that is far too easy is worse than the same answer once more.
        int MissesOf(decimal candidatePrice, decimal ratio) =>
            (ratio > difficulty.FirstMaximumRatio ? 4 : ratio < minimumRatio || ratio > maximumRatio ? 2 : 0) + ((candidatePrice > price) == wantsDearer ? 0 : 1);
    }

    private static decimal Between(decimal first, decimal last, decimal progress) => first + ((last - first) * progress);

    /// <summary>The top-level category, such as "rifles" of "rifles/ak-47".</summary>
    private static string CategoryOf(HigherOrLowerItemReadModel item) => item.CategoryPath?.Split('/')[0] ?? string.Empty;

    private static decimal RatioOf(decimal first, decimal second) => Math.Max(first, second) / Math.Min(first, second);

    /// <summary>The finalising step of SplitMix64. The framework promises no stable order for its own random numbers and hash codes.</summary>
    private static ulong Mix(ulong value)
    {
        value += 0x9E3779B97F4A7C15UL;
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
        return value ^ (value >> 31);
    }
}
