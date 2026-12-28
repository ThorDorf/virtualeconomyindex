using System.Text;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Pages.AllItems.List;

/// <summary>Turns a page of <see cref="IAllItemsPageQuery"/> into rows, and what it can be narrowed down to into links.</summary>
public sealed class AllItemsListBuilder(
    IDisplayFormatter formatter, IItemImageUrlProvider imageUrls, IStringLocalizer<AllItemsModel> text, IOptions<AllItemsListOptions> options)
{
    private const string OtherLetter = "#";
    private const int FewestKindsToName = 4;
    private const string NameBar = " | ";
    private const char CategorySeparator = '/';

    /// <summary>From this amount on a price in the currency of a game is shortened to "1.4B gp", so that it fits its row.</summary>
    private const decimal ShortPriceStart = 100_000m;

    public IReadOnlyList<AllItemsGroup> BuildGroups(AllItemsPageReadModel page, AllItemsSort order, AllItemsChoicesReadModel choices)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(choices);

        // A game with one kind of item has nothing to say about it.
        var kinds = choices.Categories.Count > 1
            ? choices.Categories.ToDictionary(category => category.Path, category => category.Name, StringComparer.Ordinal)
            : [];
        return order == AllItemsSort.Name
            ? page.Items
                .GroupBy(item => HeadingOfLetter(item.Name))
                .Select(group => new AllItemsGroup(group.Key.Anchor, group.Key.Text, group.Select(item => BuildRow(item, kinds)).ToList()))
                .ToList()
            : [new AllItemsGroup(null, null, page.Items.Select(item => BuildRow(item, kinds)).ToList())];
    }

    /// <summary>A link to every letter, on whichever page it begins; none in the order of prices.</summary>
    /// <param name="page">The page that is shown.</param>
    /// <param name="urlOfPage">The address of a page in this order.</param>
    public IReadOnlyList<AllItemsJump> BuildJumps(AllItemsPageReadModel page, Func<int, string> urlOfPage)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(urlOfPage);
        var pageSize = options.Value.PageSize;
        var jumps = new List<AllItemsJump>();
        var anchors = new HashSet<string>(StringComparer.Ordinal);
        var firstOfPage = (page.PageNumber - 1) * pageSize;
        var before = 0;
        foreach (var group in page.Groups)
        {
            var (anchor, heading) = HeadingOfLetter(group.FirstCharacter);
            var pageNumber = (before / pageSize) + 1;
            if (anchors.Add(anchor))
            {
                var isCurrent = page.PageNumber > 1 && before + group.Count > firstOfPage && jumps.TrueForAll(jump => !jump.IsCurrent);
                jumps.Add(new AllItemsJump(heading, (pageNumber == page.PageNumber ? string.Empty : urlOfPage(pageNumber)) + "#" + anchor, isCurrent));
            }

            before += group.Count;
        }

        return jumps;
    }

    /// <param name="choices">What the list can be narrowed down to.</param>
    /// <param name="filter">What is chosen.</param>
    /// <param name="urlOf">The address of the list with other choices.</param>
    public IReadOnlyList<AllItemsChoiceGroup> BuildChoices(AllItemsChoicesReadModel choices, AllItemsFilter filter, Func<AllItemsFilter, string> urlOf)
    {
        ArgumentNullException.ThrowIfNull(choices);
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentNullException.ThrowIfNull(urlOf);

        AllItemsChoice Choice(string name, int count, AllItemsFilter choice) =>
            new(name, urlOf(choice), formatter.FormatCount(count, CountContext.Table), choice == filter, count == 0 && choice != filter);

        var groups = new List<AllItemsChoiceGroup>();
        if (choices.Categories.Count > 1)
        {
            var kinds = choices.Categories.Select(category => Choice(category.Name, category.Count, filter with { CategoryPath = category.Path })).ToList();
            var visible = kinds.Take(options.Value.VisibleCategoryCount).ToList();
            var more = kinds.Skip(visible.Count).ToList();
            groups.Add(new AllItemsChoiceGroup(text["Type"].Value, [Choice(text["TypeAll"].Value, choices.CategoryTotal, filter with { CategoryPath = null }), .. visible], more));
        }

        var bands = PriceBands(choices).ToList();
        if (bands.Count > 1)
        {
            groups.Add(new AllItemsChoiceGroup(
                text["Price"].Value,
                [
                    Choice(text["PriceAll"].Value, choices.PriceSteps.Sum(step => step.Count), filter with { FromPrice = null, BelowPrice = null }),
                    .. bands.Select(band => Choice(NameOf(band.From, band.Below), band.Count, filter with { FromPrice = band.From, BelowPrice = band.Below })),
                ],
                []));
        }

        if (choices.UpCount + choices.DownCount > 0 || filter.Week is not null)
        {
            groups.Add(new AllItemsChoiceGroup(
                text["Week"].Value,
                [
                    Choice(text["WeekAll"].Value, choices.WeekTotal, filter with { Week = null }),
                    Choice(text["WeekUp"].Value, choices.UpCount, filter with { Week = AllItemsWeek.Up }),
                    Choice(text["WeekDown"].Value, choices.DownCount, filter with { Week = AllItemsWeek.Down }),
                ],
                []));
        }

        return groups;
    }

    private AllItemsRow BuildRow(AllItemsPageItemReadModel item, Dictionary<string, string> kinds)
    {
        var kind = item.CategoryPath is { } path ? kinds.GetValueOrDefault(path.Split(CategorySeparator)[0]) : null;
        var name = item.Name.TrimStart('★', ' ');
        var bar = name.IndexOf(NameBar, StringComparison.Ordinal);
        if (bar > 0)
        {
            // "Sticker | Titan (Holo) | Katowice 2014" among the stickers is "Titan (Holo), Katowice 2014".
            var first = name[..bar];
            var rest = name[(bar + NameBar.Length)..].Replace(NameBar, ", ", StringComparison.Ordinal);
            name = kind?.StartsWith(first, StringComparison.OrdinalIgnoreCase) == true ? rest : first + " " + rest;
        }

        var price = item.Price is not { } amount ? null
            : formatter.PricesAreConvertible || amount < ShortPriceStart ? formatter.FormatPrice(amount)
            : formatter.FormatShortPrice(amount);

        // Where a game has two or three kinds, such as "Members items", the line under nearly every name would be the same.
        return new AllItemsRow(name, kinds.Count < FewestKindsToName ? null : kind, item.UrlPath, imageUrls.HasPicture(item.ImageSourceUrl) ? item.ImageSourceUrl : null, price, item.ChangePercent7Days);
    }

    /// <summary>
    /// The prices to choose from, the dearest first. The few items above a step stand with it, and so do the cheapest, so that every
    /// choice holds a fair part of the game. They come from the whole game, so choosing something else does not move them.
    /// </summary>
    private IEnumerable<(decimal? From, decimal? Below, int Count)> PriceBands(AllItemsChoicesReadModel choices)
    {
        var steps = choices.AllPriceSteps.Where(step => step.Magnitude is not null).OrderByDescending(step => step.Magnitude).ToList();
        decimal? below = null;
        var waiting = 0;
        var made = 0;
        foreach (var step in steps)
        {
            waiting += step.Count;
            var magnitude = step.Magnitude!.Value;
            var isLast = step == steps[^1] || made == options.Value.PriceChoiceCount - 1;
            if (!isLast && waiting < options.Value.MinimumPriceChoiceItems)
            {
                continue;
            }

            decimal? from = isLast || magnitude < 0 ? null : AllItemsAddress.PowerOfTen(magnitude);
            yield return (from, below, choices.PriceSteps
                .Where(counted => counted.Magnitude is { } own
                    && (from is null || (own >= 0 && AllItemsAddress.PowerOfTen(own) >= from))
                    && (below is null || own < 0 || AllItemsAddress.PowerOfTen(own) < below))
                .Sum(counted => counted.Count));
            if (isLast)
            {
                yield break;
            }

            below = from;
            waiting = 0;
            made++;
        }
    }

    private string NameOf(decimal? from, decimal? below) => (from, below) switch
    {
        ({ } low, { } high) => text["PriceBetween", Limit(low), Limit(high)].Value,
        ({ } low, null) => text["PriceOver", Limit(low)].Value,
        (null, { } high) => text["PriceUnder", Limit(high)].Value,
        _ => text["PriceAll"].Value,
    };

    private string Limit(decimal amount) => WithoutZeroes(formatter.PricesAreConvertible ? formatter.FormatPrice(amount) : formatter.FormatCompactPrice(amount));

    /// <summary>"996M gp" and "$1,000" instead of "996.0M gp" and "$1,000.00".</summary>
    private static string WithoutZeroes(string price) =>
        price.Replace(".00", string.Empty, StringComparison.Ordinal).Replace(".0", string.Empty, StringComparison.Ordinal);

    /// <summary>The first letter without its accent, in upper case; names that start with no letter share one heading.</summary>
    private static (string Anchor, string Text) HeadingOfLetter(string name)
    {
        var letters = name.TrimStart('★', ' ').Normalize(NormalizationForm.FormD);
        var first = letters.Length > 0 ? char.ToUpperInvariant(letters[0]) : ' ';
        return char.IsAsciiLetterUpper(first)
            ? ("letter-" + char.ToLowerInvariant(first), first.ToString())
            : ("letter-other", OtherLetter);
    }
}
