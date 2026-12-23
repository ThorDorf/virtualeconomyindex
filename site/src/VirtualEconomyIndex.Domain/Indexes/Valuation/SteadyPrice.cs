namespace VirtualEconomyIndex.Domain.Indexes;

/// <summary>
/// Keeps one careless trade out of an index: a price far from the two closes before it counts only when another day confirms it.
/// </summary>
public static class SteadyPrice
{
    private const decimal Hundred = 100m;

    /// <summary>
    /// <paramref name="price"/>, unless it is more than <paramref name="maximumUnconfirmedChangePercent"/> away from the middle one of
    /// itself and the two closes before it; then that middle one. A price that is wrong for one day never enters, and a real move
    /// enters one day later. Without two earlier closes there is nothing to compare with, and the price counts as it is.
    /// </summary>
    public static decimal Of(decimal price, decimal? previousClose, decimal? closeBeforePrevious, decimal maximumUnconfirmedChangePercent)
    {
        if (previousClose is not { } previous || closeBeforePrevious is not { } earlier)
        {
            return price;
        }

        var middle = Math.Max(Math.Min(price, previous), Math.Min(Math.Max(price, previous), earlier));
        return Math.Abs(price - middle) * Hundred > maximumUnconfirmedChangePercent * middle ? middle : price;
    }
}
