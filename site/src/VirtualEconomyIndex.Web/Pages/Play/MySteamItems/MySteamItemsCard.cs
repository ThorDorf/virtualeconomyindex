namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>All that a shared picture says. It stands in its address, so nothing has to be kept for it, and it holds no name and no profile.</summary>
/// <param name="Day">The day of the prices.</param>
/// <param name="Cash">What is left when everything is sold for real money.</param>
/// <param name="ChangePercent">What the year did to the prices in whole percent, or null.</param>
/// <param name="Items">The items to show, the most valuable first.</param>
/// <param name="BestKeep">The item whose price did best, or null.</param>
public sealed record MySteamItemsCard(DateOnly Day, decimal Cash, int? ChangePercent, IReadOnlyList<MySteamItemsCardItem> Items, MySteamItemsCardBest? BestKeep)
{
    /// <summary>The year the changes belong to: all through January still the last one.</summary>
    public int Year => YearOf(Day);

    public static int YearOf(DateOnly day) => day.AddMonths(-1).Year;

    public static MySteamItemsCard Create(DateOnly day, MySteamItemsSummary summary, MySteamItemsOptions options)
    {
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentNullException.ThrowIfNull(options);
        return new MySteamItemsCard(
            day,
            summary.Cash,
            Whole(summary.ChangePercent),
            [.. summary.Items
                .Where(item => item.Cash > 0m && !string.IsNullOrEmpty(item.ImageKey))
                .DistinctBy(item => item.ImageKey)
                .Take(options.MaximumPictures)
                .Select(item => new MySteamItemsCardItem(item.VariantIdentifier, item.Quantity))],
            summary.BestKeep is { } best && Whole(best.ChangePercent) is { } change && change != 0 ? new MySteamItemsCardBest(best.VariantIdentifier, change) : null);
    }

    private static int? Whole(decimal? percent) => percent is { } known ? (int)Math.Round(Math.Clamp(known, -100m, 1_000_000m)) : null;
}

public sealed record MySteamItemsCardItem(int VariantIdentifier, int Quantity);

public sealed record MySteamItemsCardBest(int VariantIdentifier, int ChangePercent);
