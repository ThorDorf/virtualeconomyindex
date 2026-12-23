namespace VirtualEconomyIndex.Web.Pages.PriceHistory.Analysis;

/// <summary>The measures of the price history pages.</summary>
public static class PriceHistoryCalculator
{
    private const double IndexStart = 100;

    /// <summary>The middle one of the weekly changes, up or down, in percent.</summary>
    public static double Swing(PriceSeries prices, int weeks)
    {
        ArgumentNullException.ThrowIfNull(prices);
        var moves = Enumerable.Range(prices.LastWeek - weeks + 1, weeks)
            .Where(week => week > prices.FirstWeek)
            .Select(week => Math.Abs(prices.Move(week)))
            .Order()
            .ToList();
        return moves.Count == 0 ? 0 : (Math.Exp(moves[moves.Count / 2]) - 1) * 100;
    }

    /// <summary>
    /// The course of several items together. Each week it changes by the average change of the items that have a price in that week
    /// and the one before, each counted the same, so that a new item does not make it jump and a billion does not outweigh a rune.
    /// </summary>
    public static PriceSeries Together(IReadOnlyList<PriceSeries> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var firstWeek = items.Min(item => item.FirstWeek);
        var values = new List<double> { IndexStart };
        for (var week = firstWeek + 1; week <= items[0].LastWeek; week++)
        {
            values.Add(values[^1] * Math.Exp(items.Where(item => item.Has(week - 1)).Average(item => item.Move(week))));
        }

        return new PriceSeries(firstWeek, values);
    }

    /// <summary>The items that most often went the same way in the same week, best first.</summary>
    public static IReadOnlyList<PriceCompanion> Companions(PriceHistoryItem item, IReadOnlyList<PriceHistoryItem> others, PriceHistoryGameOptions settings)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(others);
        ArgumentNullException.ThrowIfNull(settings);
        var companions = new List<PriceCompanion>();
        foreach (var other in others.Where(other => other.Slug != item.Slug))
        {
            var firstWeek = Math.Max(Math.Max(item.Prices.FirstWeek, other.Prices.FirstWeek), item.Prices.LastWeek - settings.CompanionWeeks) + 1;
            var moves = Enumerable.Range(firstWeek, Math.Max(0, item.Prices.LastWeek - firstWeek + 1))
                .Select(week => (Own: item.Prices.Move(week), Other: other.Prices.Move(week)))
                .Where(move => move.Own != 0 && move.Other != 0)
                .ToList();
            if (moves.Count < settings.MinimumCompanionWeeks)
            {
                continue;
            }

            var same = 100 * moves.Count(move => Math.Sign(move.Own) == Math.Sign(move.Other)) / moves.Count;
            if (same >= settings.MinimumSameDirectionPercent && Correlation(moves) >= settings.MinimumCompanionCorrelation)
            {
                companions.Add(new PriceCompanion(other, same));
            }
        }

        return [.. companions.OrderByDescending(companion => companion.SameDirectionPercent).Take(settings.CompanionCount)];
    }

    /// <summary>The updates around which the price moved most, newest first.</summary>
    public static IReadOnlyList<UpdateEffect> Updates(PriceSeries prices, PriceHistoryGameOptions settings)
    {
        ArgumentNullException.ThrowIfNull(prices);
        ArgumentNullException.ThrowIfNull(settings);
        return
        [
            .. settings.Updates
                .Select(update => (Update: update, Week: PriceWeek.Of(update.Day)))
                .Select(update => (update.Update, update.Week, Factor: prices.Factor(update.Week - 1, update.Week - 1 + settings.UpdateEffectWeeks)))
                .Where(update => update.Factor is not null)
                .Select(update => new UpdateEffect(update.Update.Name, update.Update.Day, update.Week, (update.Factor!.Value - 1) * 100))
                .OrderByDescending(effect => Math.Abs(Math.Log(1 + (effect.ChangePercent / 100))))
                .Take(settings.UpdateCount)
                .OrderByDescending(effect => effect.Day),
        ];
    }

    private static double Correlation(List<(double Own, double Other)> moves)
    {
        var (own, other) = (moves.Average(move => move.Own), moves.Average(move => move.Other));
        var shared = moves.Sum(move => (move.Own - own) * (move.Other - other));
        var spread = Math.Sqrt(moves.Sum(move => Math.Pow(move.Own - own, 2)) * moves.Sum(move => Math.Pow(move.Other - other, 2)));
        return spread == 0 ? 0 : shared / spread;
    }
}
