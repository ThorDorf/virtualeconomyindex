namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>What the picture and the page say about an inventory.</summary>
/// <param name="Items">The items with a price: those that bring the most cash first, those that no marketplace buys last.</param>
/// <param name="PieceCount">All pieces that bring cash.</param>
/// <param name="Cash">What is left when all of them are sold for real money.</param>
/// <param name="UnsoldPieceCount">The pieces with a price but without a marketplace whose fee is known. They are not in <paramref name="Cash"/>.</param>
/// <param name="ChangePercent">What the prices did since the start of the year, measured on the items that had a price then; null when too few of them had one.</param>
/// <param name="ComparedPercent">The share of the value that had a price at the start of the year.</param>
/// <param name="BestKeep">The item whose price did best; null when fewer than two can be compared.</param>
public sealed record MySteamItemsSummary(
    IReadOnlyList<MySteamItemsItem> Items,
    int PieceCount,
    decimal Cash,
    int UnsoldPieceCount,
    decimal? ChangePercent,
    decimal ComparedPercent,
    MySteamItemsItem? BestKeep)
{
    public static MySteamItemsSummary Create(IEnumerable<MySteamItemsItem> items, MySteamItemsOptions options)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(options);

        var sorted = items
            .OrderByDescending(item => item.CashValue ?? -1m)
            .ThenByDescending(item => item.Value)
            .ThenBy(item => item.Title, StringComparer.Ordinal)
            .ToList();
        var total = sorted.Sum(item => item.Value);
        var compared = sorted.Where(item => item.StartPrice is > 0m).ToList();
        var comparedValue = compared.Sum(item => item.Value);

        // Measured on the larger of both days: an item that lost nearly everything counts with what it was worth.
        var startValue = compared.Sum(item => item.StartPrice!.Value * item.Quantity);
        var newValue = total - comparedValue;
        var known = Math.Max(comparedValue, startValue);
        var comparedPercent = known + newValue > 0m ? known / (known + newValue) * 100m : 0m;

        // The best of one is no news.
        var bestKeep = compared.Count < 2 ? null : compared
            .Where(item => item.StartPrice >= options.MinimumBestKeepPrice && item.ChangePercent <= options.MaximumBestKeepPercent)
            .MaxBy(item => item.ChangePercent);

        return new MySteamItemsSummary(
            sorted,
            sorted.Where(item => item.Cash is not null).Sum(item => item.Quantity),
            sorted.Sum(item => item.CashValue ?? 0m),
            sorted.Where(item => item.Cash is null).Sum(item => item.Quantity),
            comparedPercent >= options.MinimumComparedPercent && startValue > 0m ? (comparedValue - startValue) / startValue * 100m : null,
            comparedPercent,
            bestKeep);
    }
}
