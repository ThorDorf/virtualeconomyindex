#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>One item of a price list. Prices are in the currency the game is stored in (decision URL-3).</summary>
/// <param name="Name">The name of the item.</param>
/// <param name="UrlPath">The item page, or null while that page is hidden.</param>
/// <param name="Price">The latest daily close.</param>
/// <param name="PriceMonthAgo">The close 30 days earlier, or null.</param>
/// <param name="PriceBeforeWindow">The close at the start of the change window, or null.</param>
/// <param name="DailyVolume">The units traded per day, on average over the window, or null when none are known.</param>
/// <param name="DailyValue">The value traded per day, on average over the window, or null when none is known.</param>
/// <param name="Closes">The daily closes from <paramref name="PriceBeforeWindow"/> on, oldest first; empty without that close, and for a row of the most traded items that is not in the chart.</param>
public sealed record ItemPriceListRowReadModel(
    string Name,
    string? UrlPath,
    decimal Price,
    decimal? PriceMonthAgo,
    decimal? PriceBeforeWindow,
    decimal? DailyVolume,
    decimal? DailyValue,
    IReadOnlyList<ItemPriceListCloseReadModel> Closes)
{
    /// <summary>The picture of the item as the catalogue stores it, or null.</summary>
    public string? ImageSourceUrl { get; init; }

    /// <summary>The daily closes of the last 30 days, oldest first; every row has them.</summary>
    public IReadOnlyList<decimal> MonthCloses { get; init; } = [];

    /// <summary>The same closes with their dates: an item without a price before the change window has no <see cref="Closes"/>, but it has these.</summary>
    public IReadOnlyList<ItemPriceListCloseReadModel> RecentCloses { get; init; } = [];

    public decimal? ChangeMonthPercent => ChangePercent(PriceMonthAgo);

    public decimal? ChangeWindowPercent => ChangePercent(PriceBeforeWindow);

    private decimal? ChangePercent(decimal? earlier) => earlier is > 0m ? (Price - earlier.Value) / earlier.Value * 100m : null;
}
