using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.PictureNavigation;
using VirtualEconomyIndex.Web.Seo.IndexStates;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>Builds the filters of a list from the items it holds, so that every game gets the choices its own items have and no choice leads nowhere.</summary>
public sealed class ItemListFilterBarBuilder(
    IItemListRowQuery rowQuery,
    IPageIndexStateResolver indexStates,
    IDisplayFormatter formatter,
    IStringLocalizer<ItemListText> text,
    IOptions<ItemListOptions> options)
{
    /// <summary>The anchor of the filters and the list, so that a choice without JavaScript lands on them again.</summary>
    public const string Anchor = "list";

    private const string NoFollow = "nofollow";

    /// <summary>With more stops than this they lie too close for a finger, and the slider takes the coarser steps.</summary>
    private const int MaximumStops = 18;

    /// <summary>With fewer stops than this the slider takes the finer steps.</summary>
    private const int MinimumStops = 9;

    /// <summary>The steps of the price slider within every power of ten.</summary>
    private static readonly decimal[] Steps = [1m, 2m, 5m];

    private static readonly decimal[] CoarseSteps = [1m, 3m];

    private static readonly decimal[] FineSteps = [1m, 1.5m, 2m, 3m, 4m, 5m, 7m];

    /// <summary>The items of the category and of its neighbours below the same parent.</summary>
    public Task<IReadOnlyList<ItemListRowReadModel>> ReadFamilyAsync(string gameSlug, string categoryPath, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(categoryPath);
        return rowQuery.GetAsync(
            gameSlug,
            categoryPath.Split('/')[0],
            options.Value.GamesWithExteriors.Contains(gameSlug, StringComparer.Ordinal) ? options.Value.ExteriorSlugs.ToList() : [],
            cancellationToken);
    }

    /// <summary>The items of the category itself.</summary>
    public static IReadOnlyList<ItemListRowReadModel> RowsOf(IReadOnlyList<ItemListRowReadModel> family, string categoryPath) =>
        family.Where(row => IsWithin(row.CategoryPath, categoryPath)).ToList();

    public async Task<ItemListFilterBar> BuildAsync(
        ItemListRequest request,
        string gameSlug,
        string categoryPath,
        IReadOnlyList<ItemListRowReadModel> family,
        int resultCount,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(categoryPath);
        ArgumentNullException.ThrowIfNull(family);

        var barePath = PathOf(gameSlug, categoryPath);
        var rows = RowsOf(family, categoryPath);
        var (picturesLabel, pictures) = await BuildPicturesAsync(request, gameSlug, categoryPath, family, rows, cancellationToken);
        var chips = request.Filters
            .Where(filter => filter.Control == ItemListFilterControl.Chips)
            .Select(filter => new ItemListChipRow(filter.Label, BuildChips(request, filter, barePath, rows)))
            .Where(row => row.Chips.Count > 1 || row.Chips.Any(chip => chip.IsCurrent))
            .OrderBy(row => row.IsLong)
            .ToList();
        return new ItemListFilterBar(
            picturesLabel,
            pictures,
            chips,
            BuildPrice(request, barePath, rows),
            text[resultCount == 1 ? "ResultCountOne" : "ResultCount", formatter.FormatCount(resultCount, CountContext.Table)].Value,
            request.IsFiltered ? UrlOf(request.WithoutFilters(), barePath) : null);
    }

    /// <summary>The choices the list has any item for. One that finds nothing beside the other filters stays in its place without a link.</summary>
    private static List<ItemListChip> BuildChips(ItemListRequest request, IItemListFilterDefinition filter, string barePath, IReadOnlyList<ItemListRowReadModel> rows)
    {
        var current = request.FilterValues.GetValueOrDefault(filter.ParameterName);
        return filter.ChoicesFor(rows)
            .Where(choice => HasItem(rows, request.WithoutFilters().With(filter.ParameterName, choice.Value)))
            .Select(choice =>
            {
                var isCurrent = string.Equals(choice.Value, current, StringComparison.Ordinal);
                var chosen = request.With(filter.ParameterName, isCurrent ? null : choice.Value);
                return new ItemListChip(
                    choice.Label,
                    isCurrent || HasItem(rows, chosen) ? UrlOf(chosen, barePath) : null,
                    isCurrent,
                    choice.ColourHex);
            })
            .ToList();
    }

    /// <summary>
    /// One row of pictures: the groups below the list or beside it, such as the weapons of the rifles; else a filter with
    /// pictures, such as the teams of the stickers; else the other lists of the game.
    /// </summary>
    private async Task<(string Label, IReadOnlyList<PictureNavigationItem> Items)> BuildPicturesAsync(
        ItemListRequest request,
        string gameSlug,
        string categoryPath,
        IReadOnlyList<ItemListRowReadModel> family,
        IReadOnlyList<ItemListRowReadModel> rows,
        CancellationToken cancellationToken)
    {
        var parentPath = categoryPath.Split('/')[0];
        var groups = family.GroupBy(row => row.CategoryPath, StringComparer.Ordinal).ToList();
        if (groups.Count > 1)
        {
            var isParent = string.Equals(parentPath, categoryPath, StringComparison.Ordinal);
            var visible = new List<IGrouping<string, ItemListRowReadModel>>();
            foreach (var group in groups.OrderByDescending(group => group.Max(row => row.Price)))
            {
                if (!string.Equals(group.Key, parentPath, StringComparison.Ordinal)
                    && await indexStates.ResolveAsync(PathOf(gameSlug, group.Key), cancellationToken) != IndexState.Hidden)
                {
                    visible.Add(group);
                }
            }

            var faces = visible.ConvertAll(Dearest);

            // "All" has a picture of its own, not the one of the first group again.
            var known = faces.Select(face => face.Identifier).ToHashSet();
            var faceOfAll = Dearest(family.Where(row => !known.Contains(row.Identifier)).DefaultIfEmpty(family[0]));
            var pictures = await rowQuery.GetPicturesAsync([faceOfAll.Identifier, .. known], cancellationToken);

            // The other filters go along where they still find something, and are left behind where they do not.
            string GroupUrlOf(string path, IEnumerable<ItemListRowReadModel> items)
            {
                var firstPage = request with { PageNumber = 1 };
                return (HasItem(items, firstPage) ? firstPage : firstPage.WithoutFilters()).BuildUrl(PathOf(gameSlug, path), request.Sort) + "#" + Anchor;
            }

            return (text["GroupsLabel"].Value,
                visible
                    .Select((group, index) => new PictureNavigationItem(
                        faces[index].CategoryName,
                        GroupUrlOf(group.Key, group),
                        pictures.GetValueOrDefault(faces[index].Identifier),
                        string.Equals(group.Key, categoryPath, StringComparison.Ordinal),
                        Relation: RelationOf(request)))
                    .Prepend(new PictureNavigationItem(
                        text["AllOfGroup"].Value,
                        GroupUrlOf(parentPath, family),
                        pictures.GetValueOrDefault(faceOfAll.Identifier),
                        isParent,
                        Relation: RelationOf(request)))
                    .ToList());
        }

        if (request.Filters.FirstOrDefault(filter => filter.Control == ItemListFilterControl.Pictures) is { } pictureFilter)
        {
            var barePath = PathOf(gameSlug, categoryPath);
            var current = request.FilterValues.GetValueOrDefault(pictureFilter.ParameterName);
            var choices = pictureFilter.ChoicesFor(rows)
                .Select(choice => (Choice: choice, Items: MatchesOf(rows, request.With(pictureFilter.ParameterName, choice.Value)).ToList()))
                .Where(entry => entry.Items.Count > 0)
                .Select(entry => (entry.Choice, Face: Dearest(entry.Items)))
                .OrderByDescending(entry => entry.Face.Price)
                .ToList();
            var pictures = await rowQuery.GetPicturesAsync(choices.ConvertAll(entry => entry.Face.Identifier), cancellationToken);
            return (pictureFilter.Label, choices.ConvertAll(entry =>
            {
                var isCurrent = string.Equals(entry.Choice.Value, current, StringComparison.Ordinal);
                return new PictureNavigationItem(
                    entry.Choice.Label,
                    UrlOf(request.With(pictureFilter.ParameterName, isCurrent ? null : entry.Choice.Value), barePath),
                    pictures.GetValueOrDefault(entry.Face.Identifier),
                    isCurrent,
                    Relation: NoFollow);
            }));
        }

        var others = new List<PictureNavigationItem>();
        foreach (var group in await rowQuery.GetGroupsAsync(gameSlug, options.Value.MaximumGroups, cancellationToken))
        {
            var path = PathOf(gameSlug, group.CategoryPath);
            if (await indexStates.ResolveAsync(path, cancellationToken) != IndexState.Hidden)
            {
                others.Add(new PictureNavigationItem(group.CategoryName, path + "#" + Anchor, group.ImageSourceUrl, string.Equals(group.CategoryPath, categoryPath, StringComparison.Ordinal)));
            }
        }

        // The list the visitor is on is always among them, also when it is not one of the dearest.
        if (others.Count > 0 && !others.Exists(item => item.IsCurrent) && rows.Count > 0)
        {
            var face = Dearest(rows);
            var pictures = await rowQuery.GetPicturesAsync([face.Identifier], cancellationToken);
            others.Insert(0, new PictureNavigationItem(face.CategoryName, PathOf(gameSlug, categoryPath) + "#" + Anchor, pictures.GetValueOrDefault(face.Identifier), IsCurrent: true));
        }

        return (text["GroupsLabel"].Value, others.Count > 1 ? others : []);
    }

    private ItemListPriceSlider? BuildPrice(ItemListRequest request, string barePath, IReadOnlyList<ItemListRowReadModel> rows)
    {
        var withoutPrice = request.With(PriceFromFilterDefinition.Parameter, null).With(PriceToFilterDefinition.Parameter, null);
        var unit = PriceFilterDefinition.UnitOf(formatter);
        var prices = MatchesOf(rows, withoutPrice)
            .Select(row => row.PriceUnder(withoutPrice.Filter) / unit)
            .OfType<decimal>()
            .Where(price => price > 0m)
            .Order()
            .ToList();
        if (prices.Count < 2)
        {
            return null;
        }

        var from = request.Filter.MinimumPrice / unit;
        var to = request.Filter.MaximumPrice / unit;
        var stops = StopsOf(prices[0], prices[^1]);
        LeaveOutEmptySteps(stops, prices);
        stops.UnionWith(new[] { from, to }.OfType<decimal>());
        if (stops.Count < 3)
        {
            return null;
        }

        var amounts = stops.ToList();
        var bars = Enumerable.Range(0, amounts.Count - 1)
            .Select(index => prices.Count(price =>
                (index == 0 || price >= amounts[index]) && (index == amounts.Count - 2 || price < amounts[index + 1])))
            .ToList();
        var fromIndex = from is { } lowest ? amounts.IndexOf(lowest) : 0;
        var toIndex = to is { } highest ? amounts.IndexOf(highest) : amounts.Count - 1;
        return new ItemListPriceSlider(
            amounts.ConvertAll(amount => new ItemListPriceStop(ValueOf(amount), formatter.FormatPrice(amount * unit))),
            bars,
            fromIndex,
            toIndex,
            TextOf(from, to, unit),
            UrlOf(withoutPrice, barePath),
            BuildBands(withoutPrice, barePath, prices, amounts, from, to, unit));
    }

    /// <summary>A few ranges with about as many items each, between amounts the slider stops at too.</summary>
    private List<ChoiceItem> BuildBands(
        ItemListRequest withoutPrice,
        string barePath,
        List<decimal> prices,
        List<decimal> stops,
        decimal? from,
        decimal? to,
        decimal unit)
    {
        var count = options.Value.PriceBandCount;
        var borders = Enumerable.Range(1, count - 1)
            .Select(part => prices[prices.Count * part / count])
            .Select(price => stops.MinBy(stop => Math.Abs(stop - price)))
            .Where(stop => stop > prices[0] && stop <= prices[^1])
            .Distinct()
            .Order()
            .ToList();
        var bands = new List<ChoiceItem>
        {
            new(TextOf(null, null, unit), UrlOf(withoutPrice, barePath), from is null && to is null, NoFollow),
        };
        for (var index = 0; index <= borders.Count && borders.Count > 0; index++)
        {
            decimal? low = index == 0 ? null : borders[index - 1];
            decimal? high = index == borders.Count ? null : borders[index];
            if (prices.Exists(price => (low is null || price >= low) && (high is null || price <= high)))
            {
                var band = withoutPrice
                    .With(PriceFromFilterDefinition.Parameter, low is { } lowest ? ValueOf(lowest) : null)
                    .With(PriceToFilterDefinition.Parameter, high is { } highest ? ValueOf(highest) : null);
                bands.Add(new ChoiceItem(TextOf(low, high, unit), UrlOf(band, barePath), low == from && high == to, NoFollow));
            }
        }

        return bands;
    }

    private string TextOf(decimal? from, decimal? to, decimal unit) => (from, to) switch
    {
        ({ } low, { } high) => text["PriceBetween", formatter.FormatPrice(low * unit), formatter.FormatPrice(high * unit)].Value,
        ({ } low, null) => text["PriceOver", formatter.FormatPrice(low * unit)].Value,
        (null, { } high) => text["PriceUnder", formatter.FormatPrice(high * unit)].Value,
        _ => text["PriceAny"].Value,
    };

    /// <summary>Every step then has an item, so no two ends of the slider enclose nothing.</summary>
    private static void LeaveOutEmptySteps(SortedSet<decimal> stops, List<decimal> prices)
    {
        var low = stops.Min;
        foreach (var stop in stops.ToList()[1..^1])
        {
            if (prices.Exists(price => price >= low && price < stop) && prices[^1] >= stop)
            {
                low = stop;
            }
            else
            {
                stops.Remove(stop);
            }
        }
    }

    /// <summary>1, 2 and 5 of every power of ten, from the last one below the lowest price to the first one above the highest; more of them when the prices lie close together.</summary>
    internal static SortedSet<decimal> StopsOf(decimal lowest, decimal highest)
    {
        var stops = StopsOf(lowest, highest, Steps);
        return stops.Count switch
        {
            < MinimumStops => StopsOf(lowest, highest, FineSteps),
            > MaximumStops => StopsOf(lowest, highest, CoarseSteps),
            _ => stops,
        };
    }

    private static SortedSet<decimal> StopsOf(decimal lowest, decimal highest, decimal[] steps)
    {
        var power = 1m;
        while (power > lowest)
        {
            power /= 10m;
        }

        while (power * 10m <= lowest)
        {
            power *= 10m;
        }

        var all = new List<decimal>();
        while (all.Count == 0 || all[^1] < highest)
        {
            all.AddRange(steps.Select(step => step * power));
            power *= 10m;
        }

        var first = all.FindLastIndex(stop => stop <= lowest);
        var last = all.FindIndex(stop => stop >= highest);
        return [.. all[first..(last + 1)]];
    }

    private static string ValueOf(decimal amount) => amount.ToString("0.##########", CultureInfo.InvariantCulture);

    private static string? RelationOf(ItemListRequest request) => request.IsFiltered || request.Sort != ItemListSortChoice.Default || request.ShowAllColumns ? NoFollow : null;

    private static string UrlOf(ItemListRequest request, string barePath) => request.BuildUrl(barePath, request.Sort) + "#" + Anchor;

    private static string PathOf(string gameSlug, string categoryPath) => "/" + gameSlug + "/" + categoryPath + "/";

    private static bool IsWithin(string path, string categoryPath) =>
        string.Equals(path, categoryPath, StringComparison.Ordinal) || path.StartsWith(categoryPath + "/", StringComparison.Ordinal);

    private static bool HasItem(IEnumerable<ItemListRowReadModel> rows, ItemListRequest request) => rows.Any(row => row.Matches(request.Filter));

    private static IEnumerable<ItemListRowReadModel> MatchesOf(IEnumerable<ItemListRowReadModel> rows, ItemListRequest request) =>
        rows.Where(row => row.Matches(request.Filter));

    private static ItemListRowReadModel Dearest(IEnumerable<ItemListRowReadModel> rows) => rows.MaxBy(row => row.Price ?? decimal.MinValue)!;
}
