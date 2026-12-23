using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Components.PriceChart;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>Turns the items with the highest listed value into the market map and the budget row of the game hub.</summary>
public sealed class MarketMapBuilder(
    IDisplayFormatter formatter,
    IItemPictureColour pictureColour,
    IStringLocalizer<MarketMapBuilder> text,
    IOptions<GameHubOptions> options)
{
    private static readonly ChartRange[] Ranges = [ChartRange.SevenDays, ChartRange.ThirtyDays, ChartRange.NinetyDays];

    /// <summary>
    /// The map for the chosen range, or null with fewer items than the large tiles need. Without a chosen range it shows the
    /// longest one that has changes, so a young price history still colours the map.
    /// </summary>
    public MarketMapModel? BuildMap(string gameSlug, IReadOnlyList<MarketMapItemReadModel> items, ChartRange range, bool isRangeChosen)
    {
        ArgumentNullException.ThrowIfNull(items);

        var shown = items.Where(item => !string.IsNullOrWhiteSpace(item.ImageSourceUrl)).Take(options.Value.MarketMapItemCount).ToList();
        if (shown.Count < options.Value.MarketMapMinimumItemCount)
        {
            return null;
        }

        var known = Ranges.Where(candidate => shown.Any(item => Change(item, candidate) is not null)).ToList();
        var used = !isRangeChosen && known.Count > 0 && !known.Contains(range) ? known[^1] : range;
        if (known.Contains(used))
        {
            // A tile without a change says nothing, so it is left out, or stands last and small where the map needs it.
            var withChange = shown.Where(item => Change(item, used) is not null).ToList();
            shown = withChange.Count >= options.Value.MarketMapMinimumItemCount ? withChange : [.. withChange, .. shown.Except(withChange)];
        }

        shown = shown[..^((shown.Count - options.Value.MarketMapMinimumItemCount) % options.Value.MarketMapSmallTilesPerRow)];
        var path = GameHubPaths.Hub(gameSlug);
        var choices = known.Count < 2
            ? []
            : known.Select(candidate => new ChoiceItem(
                text["Range" + candidate].Value,
                candidate == ChartRangeLinks.Default ? path : path + "?" + ChartRangeLinks.RangeParameter + "=" + ChartRangeLinks.Value(candidate),
                candidate == used)).ToList();

        return new MarketMapModel(shown.Select(item => Tile(item, used)).ToList(), choices, known.Contains(used));
    }

    /// <summary>Items with a picture spread evenly from the cheapest to the most expensive; empty when there are too few to choose from.</summary>
    public IReadOnlyList<BudgetItem> BuildBudget(IReadOnlyList<MarketMapItemReadModel> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var priced = items
            .Where(item => !string.IsNullOrWhiteSpace(item.ImageSourceUrl))
            .OrderBy(item => item.Price.Amount)
            .DistinctBy(item => item.Price.Amount)
            .ToList();
        var count = Math.Min(priced.Count, options.Value.BudgetItemCount);
        if (count < options.Value.BudgetMinimumItemCount)
        {
            return [];
        }

        var row = Enumerable.Range(0, count).Select(position => priced[position * (priced.Count - 1) / (count - 1)]).ToList();
        // The start price is one in dollars; in a currency of a game the row starts a third of the way up.
        var start = formatter.PricesAreConvertible ? row.MinBy(item => Math.Abs(item.Price.Amount - options.Value.BudgetStartPrice)) : row[row.Count / 3];
        return row
            .Select(item => new BudgetItem(item.Name, item.PagePath, item.ImageSourceUrl!, formatter.FormatPrice(item.Price.Amount), IsStart: ReferenceEquals(item, start)))
            .ToList();
    }

    private static decimal? Change(MarketMapItemReadModel item, ChartRange range) => range switch
    {
        ChartRange.SevenDays => item.ChangePercent7Days,
        ChartRange.ThirtyDays => item.ChangePercent30Days,
        _ => item.ChangePercent90Days,
    };

    private MarketMapTile Tile(MarketMapItemReadModel item, ChartRange range)
    {
        var change = Change(item, range);
        return new MarketMapTile(
            item.Name,
            item.PagePath,
            item.ImageSourceUrl,
            change is null ? null : formatter.FormatChangePercent(change),
            change is { } percent ? Step(percent) : null,
            ItemTintColour.AttributeValue(pictureColour.GetHueStep(item.ImageSourceUrl)));
    }

    private int Step(decimal changePercent)
    {
        var size = Math.Abs(changePercent) >= options.Value.MarketMapLargeChangePercent ? 3
            : Math.Abs(changePercent) >= options.Value.MarketMapMediumChangePercent ? 2
            : 1;
        return formatter.GetChangeDirection(changePercent) switch
        {
            ChangeDirection.Gain => size,
            ChangeDirection.Loss => -size,
            _ => 0,
        };
    }
}
