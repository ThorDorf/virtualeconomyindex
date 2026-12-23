namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>What the picture and the page say about an inventory.</summary>
/// <param name="Year">The year the change belongs to.</param>
/// <param name="Items">The items with a price, the most valuable line first.</param>
/// <param name="PieceCount">All pieces with a price.</param>
/// <param name="Total">What they are worth today.</param>
/// <param name="Change">What the items gained or lost since the start of the year; null when not nearly all of them had a price then.</param>
/// <param name="ChangePercent">The same in percent, measured on the items that had a price then; null when too few of them had one.</param>
/// <param name="ComparedPercent">The share of the total that had a price at the start of the year.</param>
/// <param name="BestKeep">The item whose price did best; null when fewer than two can be compared.</param>
public sealed record MySteamItemsSummary(
    int Year,
    IReadOnlyList<MySteamItemsItem> Items,
    int PieceCount,
    decimal Total,
    decimal? Change,
    decimal? ChangePercent,
    decimal ComparedPercent,
    MySteamItemsItem? BestKeep)
{
    public static MySteamItemsSummary Create(int year, IEnumerable<MySteamItemsItem> items, MySteamItemsOptions options)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(options);

        var sorted = items.OrderByDescending(item => item.Value).ThenBy(item => item.Title, StringComparer.Ordinal).ToList();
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
            year,
            sorted,
            sorted.Sum(item => item.Quantity),
            total,
            comparedPercent >= options.MinimumPercentForAmount ? comparedValue - startValue : null,
            comparedPercent >= options.MinimumComparedPercent && startValue > 0m ? (comparedValue - startValue) / startValue * 100m : null,
            comparedPercent,
            bestKeep);
    }
}
