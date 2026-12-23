namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>What is worth telling about a price.</summary>
public enum PriceStoryKind
{
    HalfPrice,
    TwicePrice,
    Lowest,
    Highest,
    SinceWeek,
    SinceMonth,
}

/// <summary>The strongest thing to say about one price.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="ChangePercent">The change from the close it starts at to the price now.</param>
/// <param name="Strength">How much of a surprise it is; the item with the highest one gets the post.</param>
/// <param name="StartIndex">The close it starts at. The words, the prices and the graph all start there, so that they always agree.</param>
public sealed record PriceStory(PriceStoryKind Kind, decimal ChangePercent, decimal Strength, int StartIndex)
{
    private const int NeighbourDays = 7;
    private const decimal RecordMargin = 0.02m;
    private const decimal OddDayMargin = 0.05m;

    /// <summary>Null when there is nothing honest to say. The closes are oldest first and end before today.</summary>
    /// <param name="price">The price now.</param>
    /// <param name="closes">The daily closes.</param>
    /// <param name="weekIndex">The close of a week ago, or -1 when that day has none.</param>
    public static PriceStory? Of(decimal price, IReadOnlyList<decimal> closes, int weekIndex)
    {
        ArgumentNullException.ThrowIfNull(closes);
        List<PriceStory> stories = [];
        if (weekIndex >= 0 && !IsOddDay(closes, weekIndex))
        {
            var change = ChangeOf(price, closes[weekIndex]);
            stories.Add(new(PriceStoryKind.SinceWeek, change, Math.Abs(change), weekIndex));
        }

        if (!IsOddDay(closes, 0))
        {
            var change = ChangeOf(price, closes[0]);
            stories.Add(new(PriceStoryKind.SinceMonth, change, Math.Abs(change) / 2, 0));
            if (change is >= -53 and <= -47)
            {
                stories.Add(new(PriceStoryKind.HalfPrice, change, 150, 0));
            }

            if (change is >= 95 and <= 110)
            {
                stories.Add(new(PriceStoryKind.TwicePrice, change, 150, 0));
            }

            if (change < 0 && price < closes.Min() * (1 - RecordMargin))
            {
                stories.Add(new(PriceStoryKind.Lowest, change, 40, 0));
            }

            if (change > 0 && price > closes.Max() * (1 + RecordMargin))
            {
                stories.Add(new(PriceStoryKind.Highest, change, 40, 0));
            }
        }

        return stories.MaxBy(story => story.Strength);
    }

    private static decimal ChangeOf(decimal price, decimal start) => start == 0 ? 0 : ((price / start) - 1) * 100;

    /// <summary>A start on a day with a strange price would make a change that never was.</summary>
    private static bool IsOddDay(IReadOnlyList<decimal> closes, int index)
    {
        var first = Math.Clamp(index - (NeighbourDays / 2), 0, Math.Max(0, closes.Count - NeighbourDays));
        var week = closes.Skip(first).Take(NeighbourDays).Order().ToList();
        var middle = week[week.Count / 2];
        return Math.Abs(closes[index] - middle) > middle * OddDayMargin;
    }
}
