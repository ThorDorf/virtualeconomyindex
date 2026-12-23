namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>What is worth telling about a price.</summary>
public enum PriceStoryKind
{
    HalfPrice,
    TwicePrice,
    Lowest,
    Highest,
    SinceYesterday,
    SinceMonth,
}

/// <summary>The strongest thing to say about one price.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="ChangePercent">The change it speaks of.</param>
/// <param name="Strength">How much of a surprise it is; the item with the highest one gets the post.</param>
public sealed record PriceStory(PriceStoryKind Kind, decimal ChangePercent, decimal Strength)
{
    private const int StartDays = 7;
    private const decimal RecordMargin = 0.02m;
    private const decimal OddDayMargin = 0.05m;

    /// <summary>The closes are oldest first and end before today.</summary>
    public static PriceStory Of(decimal price, decimal changeSinceYesterday, IReadOnlyList<decimal> closes)
    {
        ArgumentNullException.ThrowIfNull(closes);

        // The first close, as on the page of the item; the middle of the first week when that day was an odd one.
        var middle = closes.Take(StartDays).Order().ElementAt(Math.Min(StartDays, closes.Count) / 2);
        var start = Math.Abs(closes[0] - middle) <= middle * OddDayMargin ? closes[0] : middle;
        var ratio = start == 0 ? 1 : price / start;
        var sinceStart = (ratio - 1) * 100;
        List<PriceStory> stories =
        [
            new(PriceStoryKind.SinceYesterday, changeSinceYesterday, Math.Abs(changeSinceYesterday)),
            new(PriceStoryKind.SinceMonth, sinceStart, Math.Abs(sinceStart) / 2),
        ];
        if (ratio is >= 0.45m and <= 0.55m)
        {
            stories.Add(new(PriceStoryKind.HalfPrice, sinceStart, 100));
        }

        if (ratio is >= 1.9m and <= 2.2m)
        {
            stories.Add(new(PriceStoryKind.TwicePrice, sinceStart, 100));
        }

        if (price < closes.Min() * (1 - RecordMargin))
        {
            stories.Add(new(PriceStoryKind.Lowest, sinceStart, 40));
        }

        if (price > closes.Max() * (1 + RecordMargin))
        {
            stories.Add(new(PriceStoryKind.Highest, sinceStart, 40));
        }

        return stories.MaxBy(story => story.Strength)!;
    }
}
