using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;

namespace VirtualEconomyIndex.Web.Pages.LeftTheArmory;

/// <summary><c>/cs2/left-the-armory/</c>: the price of every item that left the Armory, then and now (<c>?item=awp-cmyk</c> for one).</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class LeftTheArmoryModel(
    ArmoryDepartureList list,
    IPagePatternBuilder pagePatternBuilder,
    IItemPictureColour pictureColour,
    IDisplayFormatter formatter,
    IStringLocalizer<LeftTheArmoryModel> text) : PublicPageModel
{
    public const string Path = "/cs2/left-the-armory/";
    public const string ItemParameter = "item";

    /// <summary>The item on the first screen: its price more than doubled after it left, and lost all of it again.</summary>
    private const string FirstItem = "desert-eagle-starcade";

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    public ArmoryDepartureList List => list;

    /// <summary>True when the visitor chose an item, so that its own change is the large number.</summary>
    public bool IsChosen { get; private set; }

    public ArmoryDeparture Departure { get; private set; } = null!;

    public ArmoryItem Item { get; private set; } = null!;

    public ArmoryGraph Graph { get; private set; } = null!;

    public IStringLocalizer<LeftTheArmoryModel> Text => text;

    public static DateTime CountedAt(ArmoryDepartureList list)
    {
        ArgumentNullException.ThrowIfNull(list);
        return list.LastDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
    }

    public IActionResult OnGet([FromQuery(Name = ItemParameter)] string? item)
    {
        var chosen = list.Find(item);
        IsChosen = chosen is not null;
        (Departure, Item) = chosen ?? list.Find(FirstItem) ?? (list.Departures[0], list.Departures[0].Items[0]);
        Graph = new ArmoryGraph(Item, Departure.Day);

        this.SetPageType(WebPageTypes.ItemList);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle"].Value);
        Metadata.Description = text["PageDescription", list.CheaperCount, list.ItemCount].Value;
        Metadata.CanonicalPath = Path;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.ContentModifiedAtUtc = CountedAt(list);
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["BreadcrumbGame"].Value, "/cs2/"),
            new BreadcrumbEntry(text["BreadcrumbPage"].Value, null),
        ];
        Metadata.OpenGraph.Card = new PageShareCard(
            IsChosen ? text["ShareCardItem", Item.Name].Value : text["ShareCardTitle", list.CheaperCount, list.ItemCount].Value,
            (IsChosen ? [Item] : ShareCardItems()).Select(shown => ShareCardTiles.Moved(shown.Picture, shown.ChangePercent)));
        return Page();
    }

    public int? TintOf(ArmoryItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return pictureColour.GetHueStep(item.Picture);
    }

    public string Price(decimal price) => formatter.FormatPrice(price);

    public static string Change(ArmoryItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return Change((int)Math.Round(item.ChangePercent, MidpointRounding.AwayFromZero));
    }

    public static string Change(int percent) =>
        (percent < 0 ? "\u2212" : percent > 0 ? "+" : string.Empty) + Math.Abs(percent).ToString(Culture) + "%";

    /// <summary>"1 October 2025", or "July 2025" where the day itself is not certain.</summary>
    public static string DayOf(ArmoryDeparture departure)
    {
        ArgumentNullException.ThrowIfNull(departure);
        return departure.Day.ToString(departure.IsCertain ? "d MMMM yyyy" : "MMMM yyyy", Culture);
    }

    public string LastDay => list.LastDay.ToString("d MMMM yyyy", Culture);

    /// <summary>The dearest guns: pictures people know.</summary>
    private IEnumerable<ArmoryItem> ShareCardItems() => list.Departures.SelectMany(departure => departure.Items).OrderByDescending(item => item.Leaving);
}
