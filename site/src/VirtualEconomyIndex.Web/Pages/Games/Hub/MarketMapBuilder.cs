using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Components.PriceChart;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Support;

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
    public MarketMapModel? BuildMap(string gameSlug, IReadOnlyList<MarketMapItemReadModel> items, ChartRange range, bool isRangeChosen, string gameShortName = "")
    {
        ArgumentNullException.ThrowIfNull(items);

        var shown = items.Where(item => !string.IsNullOrWhiteSpace(item.ImageSourceUrl)).Take(options.Value.MarketMapItemCount).ToList();
        if (shown.Count < options.Value.MarketMapMinimumItemCount)
        {
            return null;
        }

        // While most items have no older price yet, a grey map with a few coloured tiles would say nothing.
        var known = Ranges.Where(candidate => shown.Count(item => Change(item, candidate) is not null) * 2 >= shown.Count).ToList();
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

        var hasChanges = known.Contains(used);

        // The sources of some games name one price and no quantity: then the listed value is the price and says nothing about money listed.
        var isByPrice = shown.All(item => item.ListedValue == item.Price.Amount);
        var caption = (isByPrice, hasChanges) switch
        {
            (true, true) => text["CaptionByPrice", text["Period" + used].Value].Value,
            (true, false) => string.Empty,
            (false, true) => text.ForGame("Caption", gameShortName, text["Period" + used].Value),
            _ => text.ForGame("CaptionWithoutChanges", gameShortName),
        };
        return new MarketMapModel(
            shown.Select(item => Tile(item, hasChanges ? Change(item, used) : null)).ToList(),
            choices,
            caption,
            Heading: isByPrice ? text["HeadingByPrice"].Value : null);
    }

    /// <summary>Items from the cheapest to the most expensive with the quick choices of the game; null when there are too few to choose from.</summary>
    public BudgetRow? BuildBudget(string gameSlug, IReadOnlyList<MarketMapItemReadModel> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var quickPrices = options.Value.BudgetQuickPrices.GetValueOrDefault(gameSlug, []);
        var priced = items
            .Where(item => item.Price.Amount > 0m && (quickPrices.Count > 0 || !string.IsNullOrWhiteSpace(item.ImageSourceUrl)))
            .OrderBy(item => item.Price.Amount)
            .DistinctBy(item => item.Price.Amount)
            .ToList();
        if (Math.Min(priced.Count, options.Value.BudgetItemCount) < options.Value.BudgetMinimumItemCount)
        {
            return null;
        }

        var row = quickPrices.Count > 0 ? ClimbEvenly(priced, quickPrices) : SpreadEvenly(priced);
        var start = Nearest(row, quickPrices.Count > 0 ? quickPrices[quickPrices.Count / 2] : options.Value.BudgetStartPrice);
        if (ReferenceEquals(start, row[0]))
        {
            // In a game whose items cost millions the start price is below all of them; from the middle a visitor can go both ways.
            start = row[row.Count / 2];
        }

        return new BudgetRow(
            text.ForGame("BudgetHeading", gameSlug),
            text.ForGame("BudgetHeadingWithPrice", gameSlug, "{0}"),
            row.Select(item => new BudgetItem(
                item.Name,
                item.PagePath,
                string.IsNullOrWhiteSpace(item.ImageSourceUrl) ? null : item.ImageSourceUrl,
                formatter.FormatShortPrice(item.Price.Amount),
                IsStart: ReferenceEquals(item, start),
                ItemTintColour.AttributeValue(pictureColour.GetHueStep(item.ImageSourceUrl, gameSlug)),
                VariantLabels.Shown(item.VersionLabel))).ToList(),
            quickPrices
                .Select(price => (Price: price, Item: Nearest(row, price)))
                .Where(choice => IsAbout(choice.Item.Price.Amount, choice.Price))
                .Select(choice => new BudgetQuickChoice(formatter.FormatShortPrice(choice.Price), row.IndexOf(choice.Item)))
                .ToList());
    }

    private List<MarketMapItemReadModel> SpreadEvenly(List<MarketMapItemReadModel> priced)
    {
        var count = Math.Min(priced.Count, options.Value.BudgetItemCount);
        return Enumerable.Range(0, count).Select(position => priced[position * (priced.Count - 1) / (count - 1)]).ToList();
    }

    /// <summary>Every step multiplies the price by the same factor, so a few coins and a fortune get equal room; the quick choices are always among the steps.</summary>
    private List<MarketMapItemReadModel> ClimbEvenly(List<MarketMapItemReadModel> priced, IReadOnlyList<decimal> quickPrices)
    {
        var count = options.Value.BudgetItemCount;
        if (priced.Count <= count)
        {
            return priced;
        }

        var lowest = (double)priced[0].Price.Amount;
        var factor = (double)priced[^1].Price.Amount / lowest;
        return Enumerable.Range(0, count)
            .Select(step => (decimal)(lowest * Math.Pow(factor, (double)step / (count - 1))))
            .Concat(quickPrices)
            .Select(price => Nearest(priced, price))
            .Distinct()
            .OrderBy(item => item.Price.Amount)
            .ToList();
    }

    /// <summary>One tile, coloured by its change.</summary>
    public MarketMapTile CreateTile(string name, string path, string? imageKey, decimal? changePercent, string? priceText = null) => new(
        name,
        path,
        imageKey,
        changePercent is null ? null : formatter.FormatChangePercent(changePercent),
        changePercent is { } percent ? Step(percent) : null,
        priceText);

    private static MarketMapItemReadModel Nearest(List<MarketMapItemReadModel> items, decimal price) =>
        items.MinBy(item => Math.Abs(item.Price.Amount - price))!;

    /// <summary>A quick choice of 2,000 gold must not lead to an item of 300.</summary>
    private static bool IsAbout(decimal amount, decimal price) => amount >= price / 2m && amount <= price * 2m;

    private static decimal? Change(MarketMapItemReadModel item, ChartRange range) => range switch
    {
        ChartRange.SevenDays => item.ChangePercent7Days,
        ChartRange.ThirtyDays => item.ChangePercent30Days,
        _ => item.ChangePercent90Days,
    };

    private MarketMapTile Tile(MarketMapItemReadModel item, decimal? change) => CreateTile(item.Name, item.PagePath, item.ImageSourceUrl, change, formatter.FormatShortPrice(item.Price.Amount, item.Price.CurrencyCode));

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
