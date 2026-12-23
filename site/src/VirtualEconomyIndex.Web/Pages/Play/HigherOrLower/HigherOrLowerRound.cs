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
    /// Draws at most <paramref name="questionCount"/> + 1 items. Neighbours differ by at least
    /// <paramref name="minimumPriceDifferencePercent"/>, and by at most <paramref name="maximumPriceRatio"/> times while such an
    /// item is left. The dearest items of a game are often all of one kind, such as knives: among the items that fit, one of the
    /// top-level category drawn least so far comes first. The list is shorter when no further item differs enough.
    /// </summary>
    public static IReadOnlyList<HigherOrLowerItemReadModel> Draw(
        IReadOnlyList<HigherOrLowerItemReadModel> items,
        ulong seed,
        int questionCount,
        decimal minimumPriceDifferencePercent,
        decimal maximumPriceRatio)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfLessThan(questionCount, 1);

        var remaining = items
            .OrderBy(item => Mix(Mix(seed) ^ (uint)item.VariantIdentifier))
            .ThenBy(item => item.VariantIdentifier)
            .ToList();
        var minimumRatio = 1m + (minimumPriceDifferencePercent / 100m);
        var drawn = new List<HigherOrLowerItemReadModel>(questionCount + 1);

        while (remaining.Count > 0 && drawn.Count <= questionCount)
        {
            var position = drawn.Count == 0 ? 0 : FindNext(remaining, drawn, minimumRatio, maximumPriceRatio);
            if (position < 0)
            {
                break;
            }

            drawn.Add(remaining[position]);
            remaining.RemoveAt(position);
        }

        return drawn;
    }

    private static int FindNext(List<HigherOrLowerItemReadModel> remaining, List<HigherOrLowerItemReadModel> drawn, decimal minimumRatio, decimal maximumRatio)
    {
        var price = drawn[^1].ClosePrice;
        var drawnOfCategory = drawn.CountBy(CategoryOf).ToDictionary();
        var candidates = remaining
            .Select((item, position) => (Position: position, Ratio: RatioOf(item.ClosePrice, price), Drawn: drawnOfCategory.GetValueOrDefault(CategoryOf(item))))
            .Where(candidate => candidate.Ratio >= minimumRatio)
            .ToList();
        return candidates.Count == 0
            ? -1
            : candidates.OrderBy(candidate => candidate.Ratio > maximumRatio).ThenBy(candidate => candidate.Drawn).ThenBy(candidate => candidate.Position).First().Position;
    }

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
