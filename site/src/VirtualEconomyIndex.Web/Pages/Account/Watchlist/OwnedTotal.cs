using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>
/// What the items of one currency are worth together. The currencies of games cannot be bought or sold for dollars at a price we
/// know, so there is never one sum over two currencies: every game with its own currency has its own total.
/// </summary>
/// <param name="CurrencyCode">The currency.</param>
/// <param name="Items">The items with a price, the most valuable first.</param>
/// <param name="Value">What they are worth now.</param>
/// <param name="Change">What they gained or lost in 24 hours; null when that is unknown for too much of the value.</param>
/// <param name="Points">What the same items were worth on each day, oldest first and now as the last; empty when too little is known.</param>
public sealed record OwnedTotal(string CurrencyCode, IReadOnlyList<OwnedItem> Items, decimal Value, decimal? Change, IReadOnlyList<ChartPoint> Points)
{
    /// <summary>The change in percent of the value 24 hours ago, or null.</summary>
    public decimal? ChangePercent => Change is { } change && Value - change > 0m ? change / (Value - change) * 100m : null;

    /// <param name="items">The owned items, each thing once.</param>
    /// <param name="today">The day of the prices.</param>
    /// <param name="minimumKnownPercent">The share of the value that has to be known for the change and for the first day of the line.</param>
    /// <param name="dollarCode">The currency that stands first.</param>
    /// <returns>One total for each currency, dollars first, then the one with the most kinds of items.</returns>
    public static IReadOnlyList<OwnedTotal> Create(IEnumerable<OwnedItem> items, DateOnly today, int minimumKnownPercent, string dollarCode)
    {
        ArgumentNullException.ThrowIfNull(items);

        return [.. items
            .Where(owned => owned.Item.Price is > 0m)
            .GroupBy(owned => owned.Item.CurrencyCode, StringComparer.Ordinal)
            .Select(group => Sum(group.Key, [.. group.OrderByDescending(owned => owned.Value).ThenBy(owned => owned.Item.ItemName, StringComparer.Ordinal)], today, minimumKnownPercent))
            .OrderByDescending(total => total.CurrencyCode == dollarCode)
            .ThenByDescending(total => total.Items.Count)
            .ThenBy(total => total.CurrencyCode, StringComparer.Ordinal)];
    }

    private static OwnedTotal Sum(string currencyCode, IReadOnlyList<OwnedItem> items, DateOnly today, int minimumKnownPercent)
    {
        var value = items.Sum(owned => owned.Value!.Value);
        var needed = value * minimumKnownPercent / 100m;

        // An item that lost everything has no price of the day before to count back to.
        var moved = items.Where(owned => owned.Item.ChangePercent24Hours is > -100m).ToList();
        decimal? change = moved.Sum(owned => owned.Value!.Value) >= needed
            ? moved.Sum(owned => owned.Value!.Value - (owned.Value.Value / (1m + (owned.Item.ChangePercent24Hours!.Value / 100m))))
            : null;
        return new OwnedTotal(currencyCode, items, value, change, BuildPoints(items, value, needed, today));
    }

    /// <summary>
    /// A day without a close keeps the last one. The line begins where nearly all of the value has a close; the few younger items
    /// stand in it at their first close, so that the day they appear is not a jump.
    /// </summary>
    private static List<ChartPoint> BuildPoints(IReadOnlyList<OwnedItem> items, decimal value, decimal needed, DateOnly today)
    {
        var days = items.SelectMany(owned => owned.Item.Closes).Select(close => close.Date).Where(day => day < today).Distinct().Order().ToList();
        var known = 0m;
        var firstDay = items
            .Where(owned => owned.Item.Closes.Count > 0)
            .GroupBy(owned => owned.Item.Closes[0].Date, owned => owned.Value!.Value)
            .OrderBy(group => group.Key)
            .Where(group => (known += group.Sum()) >= needed)
            .Select(group => (DateOnly?)group.Key)
            .FirstOrDefault();
        if (firstDay is null)
        {
            return [];
        }

        var closes = items.Select(owned => (owned.Quantity, Closes: owned.Item.Closes, Price: owned.Item.Price!.Value)).ToList();
        var positions = new int[closes.Count];
        var points = new List<ChartPoint>();
        foreach (var day in days)
        {
            var sum = 0m;
            for (var index = 0; index < closes.Count; index++)
            {
                var own = closes[index].Closes;
                while (positions[index] + 1 < own.Count && own[positions[index] + 1].Date <= day)
                {
                    positions[index]++;
                }

                sum += closes[index].Quantity * (own.Count == 0 ? closes[index].Price : own[positions[index]].Value);
            }

            if (day >= firstDay)
            {
                points.Add(new ChartPoint(day, sum));
            }
        }

        points.Add(new ChartPoint(today, value));
        return points;
    }
}
