namespace VirtualEconomyIndex.Domain.Indexes;

/// <summary>
/// Decides whether a value that adds up everything for sale may be compared with its previous daily close. Such a total also moves
/// when more is counted than the day before, for example a new marketplace; a basket index holds fixed amounts and cannot.
/// </summary>
public static class ComparableClose
{
    private const decimal Hundred = 100m;

    /// <summary>
    /// <paramref name="previousClose"/>, or <c>null</c> when <paramref name="value"/> is more than <paramref name="maximumChangePercent"/>
    /// away from it: a whole market does not move that far in a day, so the two did not count the same things.
    /// </summary>
    public static decimal? Of(decimal value, decimal? previousClose, decimal maximumChangePercent) =>
        previousClose is { } previous && previous > 0m && Math.Abs(value - previous) * Hundred <= maximumChangePercent * previous
            ? previous
            : null;
}
