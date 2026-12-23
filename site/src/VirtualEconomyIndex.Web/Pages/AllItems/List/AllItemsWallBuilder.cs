using System.Globalization;
using System.Text;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Pages.AllItems.List;

/// <summary>Turns a page of <see cref="IAllItemsPageQuery"/> into tiles under letters or price steps, and links to every letter or step of the game.</summary>
public sealed class AllItemsWallBuilder(
    IDisplayFormatter formatter, IItemPictureColour pictureColour, IItemImageUrlProvider imageUrls, IStringLocalizer<AllItemsModel> text,
    IOptions<AllItemsListOptions> options)
{
    private const string OtherLetter = "#";
    private const string NameBar = " | ";

    /// <summary>From this amount on a price in the currency of a game is shortened to "1.4B gp", so that it fits its tile.</summary>
    private const decimal ShortPriceStart = 100_000m;

    public IReadOnlyList<AllItemsGroup> BuildGroups(AllItemsPageReadModel page, AllItemsSort order)
    {
        ArgumentNullException.ThrowIfNull(page);
        var highest = HighestStep(page);
        return page.Items
            .GroupBy(item => order == AllItemsSort.Name ? HeadingOfLetter(item.Name) : HeadingOfStep(AllItemsPrice.MagnitudeOf(item.Price), highest))
            .Select(group => new AllItemsGroup(group.Key.Anchor, group.Key.Text, group.Select(BuildTile).ToList()))
            .ToList();
    }

    /// <param name="page">The page that is shown.</param>
    /// <param name="order">Its order.</param>
    /// <param name="pageSize">The number of items on a page.</param>
    /// <param name="urlOfPage">The address of a page in this order.</param>
    public IReadOnlyList<AllItemsJump> BuildJumps(AllItemsPageReadModel page, AllItemsSort order, int pageSize, Func<int, string> urlOfPage)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(urlOfPage);
        var jumps = new List<AllItemsJump>();
        var anchors = new HashSet<string>(StringComparer.Ordinal);
        var highest = HighestStep(page);
        var firstOfPage = (page.PageNumber - 1) * pageSize;
        var before = 0;
        foreach (var group in page.Groups)
        {
            var (anchor, heading) = order == AllItemsSort.Name
                ? HeadingOfLetter(group.FirstCharacter ?? string.Empty)
                : HeadingOfStep(group.PriceMagnitude, highest);
            var pageNumber = (before / pageSize) + 1;
            if (anchors.Add(anchor))
            {
                jumps.Add(new AllItemsJump(heading, (pageNumber == page.PageNumber ? string.Empty : urlOfPage(pageNumber)) + "#" + anchor, page.PageNumber > 1 && before + group.Count > firstOfPage && jumps.TrueForAll(jump => !jump.IsCurrent)));
            }

            before += group.Count;
        }

        return jumps;
    }

    private AllItemsTile BuildTile(AllItemsPageItemReadModel item)
    {
        var name = item.Name.TrimStart('★', ' ');
        var bar = name.IndexOf(NameBar, StringComparison.Ordinal);
        var price = item.Price is not { } amount ? null
            : formatter.PricesAreConvertible || amount < ShortPriceStart ? formatter.FormatPrice(amount)
            : WithoutZeroes(formatter.FormatCompactPrice(amount));
        var parts = price?.Split((char[]?)null) ?? [];
        var unit = parts.Length == 2 && parts[1].All(char.IsLetter) ? parts[1] : null;
        var hasPicture = imageUrls.HasPicture(item.ImageSourceUrl);
        return new AllItemsTile(
            bar > 0 ? name[..bar] : null,
            bar > 0 ? name[(bar + NameBar.Length)..].Replace(NameBar, ", ", StringComparison.Ordinal) : name,
            item.UrlPath,
            hasPicture ? item.ImageSourceUrl : null,
            ItemTintColour.AttributeValue(hasPicture ? pictureColour.GetHueStep(item.ImageSourceUrl) : ItemTintColour.OfName(name)),
            unit is null ? price : parts[0],
            unit);
    }

    /// <summary>The step that opens the page. The few items above it stand with it, so that a page never opens with one item under a heading.</summary>
    private int? HighestStep(AllItemsPageReadModel page)
    {
        var count = 0;
        foreach (var group in page.Groups)
        {
            count += group.Count;
            if (count >= options.Value.MinimumOpeningItems)
            {
                return group.PriceMagnitude;
            }
        }

        return null;
    }

    /// <summary>"Over 1B gp" for the highest step of the page and "Under 1B gp" for the one below it.</summary>
    private (string Anchor, string Text) HeadingOfStep(int? magnitude, int? highest)
    {
        if (magnitude is not { } ownStep)
        {
            return ("without-price", text["WithoutPrice"].Value);
        }

        var step = Math.Min(ownStep, highest ?? ownStep);
        var isHighest = step == highest && step > AllItemsPrice.LowestMagnitude;
        var limit = 1m;
        for (var power = isHighest ? step : step + 1; power > 0; power--)
        {
            limit *= 10m;
        }

        var limitText = WithoutZeroes(formatter.PricesAreConvertible ? formatter.FormatPrice(limit) : formatter.FormatCompactPrice(limit));
        var anchor = step == AllItemsPrice.LowestMagnitude ? "price-lowest" : "price-" + step.ToString(CultureInfo.InvariantCulture);
        return (anchor, text[isHighest ? "PriceOver" : "PriceUnder", limitText].Value);
    }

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
