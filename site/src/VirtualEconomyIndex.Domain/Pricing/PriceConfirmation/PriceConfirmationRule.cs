namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>
/// Tells a real move of a price from one odd sale. A card that hardly ever sells stands still for weeks, and one sale then lifts its
/// price to a new level in a day; such a change is not confirmed and is not shown.
/// </summary>
/// <param name="AlwaysShownPercent">A change up to this size, up or down, is always shown.</param>
/// <param name="MaximumDayStepPercent">No single day of a confirmed change moved the price by more than this.</param>
/// <param name="MinimumMovedDays">The price of a confirmed change moved on at least this many days.</param>
/// <param name="MinimumMovePercent">A smaller step from one day to the next is no move.</param>
public sealed record PriceConfirmationRule(decimal AlwaysShownPercent, decimal MaximumDayStepPercent, int MinimumMovedDays, decimal MinimumMovePercent)
{
    /// <summary>Whether <paramref name="changePercent"/> may be shown.</summary>
    /// <param name="changePercent">The change.</param>
    /// <param name="closes">The closes of the last 30 days and the price of today, oldest first.</param>
    public bool IsConfirmed(decimal changePercent, IReadOnlyList<decimal> closes)
    {
        ArgumentNullException.ThrowIfNull(closes);

        return Math.Abs(changePercent) <= AlwaysShownPercent
            || (Steps(closes).Count(step => Math.Abs(step) >= MinimumMovePercent) >= MinimumMovedDays
                && Steps(closes).All(step => Math.Abs(step) <= MaximumDayStepPercent));
    }

    /// <summary>Whether the price rose by more than <see cref="MaximumDayStepPercent"/> within one day.</summary>
    public bool HasJump(IReadOnlyList<decimal> closes)
    {
        ArgumentNullException.ThrowIfNull(closes);

        return Steps(closes).Any(step => step > MaximumDayStepPercent);
    }

    private static IEnumerable<decimal> Steps(IReadOnlyList<decimal> closes) =>
        closes.Zip(closes.Skip(1)).Where(pair => pair.First > 0m).Select(pair => (pair.Second / pair.First - 1m) * 100m);
}
