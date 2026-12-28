using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;

namespace VirtualEconomyIndex.Web.Pages.FamousInventories;

/// <summary><c>/inventories/{slug}/</c>: the items of one known player, what they are worth, and which of them moved the total.</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class FamousInventoryModel(
    FamousInventoryBoard board,
    IDailyClosesQuery closes,
    IOptions<FamousInventoriesOptions> options,
    IPagePatternBuilder pagePatternBuilder,
    IDisplayFormatter formatter,
    TimeProvider timeProvider,
    IStringLocalizer<FamousInventoryModel> text) : PublicPageModel
{
    private const int MoverCount = 4;
    private const int NeighbourCount = 6;

    /// <summary>A smaller effect on the total is not worth a line.</summary>
    private const decimal SmallestMove = 1m;

    public IStringLocalizer<FamousInventoryModel> Text => text;

    public FamousInventory Inventory { get; private set; } = null!;

    /// <summary>The place among all, 1 for the most valuable.</summary>
    public int Place { get; private set; }

    public int PeopleCount { get; private set; }

    /// <summary>The items that moved the total most in 24 hours.</summary>
    public IReadOnlyList<FamousItem> Movers { get; private set; } = [];

    /// <summary>What today's items were worth on each day; empty when too few of them have a history.</summary>
    public IReadOnlyList<ChartPoint> Points { get; private set; } = [];

    /// <summary>The others that are nearest in value.</summary>
    public IReadOnlyList<FamousInventory> Others { get; private set; } = [];

    public int GraphDays => Points.Count - 1;

    public IEnumerable<FamousItem> ListedItems => Inventory.Items.Take(options.Value.MaximumListedItems);

    public string SteamAddress => $"https://steamcommunity.com/profiles/{Inventory.Person.SteamIdentifier}/inventory/";

    public async Task<IActionResult> OnGetAsync(string slug, CancellationToken cancellationToken)
    {
        if (options.Value.People.All(person => person.Slug != slug))
        {
            return NotFound();
        }

        var all = (await board.GetAsync(cancellationToken)).ToList();
        var place = all.FindIndex(inventory => inventory.Person.Slug == slug);
        if (place < 0)
        {
            // Closed since: a film can still send people here.
            return Redirect(FamousInventoriesPaths.Page);
        }

        (Inventory, Place, PeopleCount) = (all[place], place + 1, all.Count);
        Movers = [.. Inventory.Items.Where(item => Math.Abs(item.DayChange) >= SmallestMove).OrderByDescending(item => Math.Abs(item.DayChange)).Take(MoverCount)];
        Others = [.. all.Skip(Math.Clamp(place - NeighbourCount / 2, 0, Math.Max(0, all.Count - NeighbourCount - 1))).Where(inventory => inventory != Inventory).Take(NeighbourCount)];
        Points = await ReadPointsAsync(cancellationToken);

        var name = Inventory.Person.Name;
        this.SetPageType(WebPageTypes.ItemList);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle", name].Value);
        Metadata.Description = text["PageDescription", name, Whole(Inventory.Value), Inventory.Face.Title].Value;
        Metadata.CanonicalPath = Inventory.Path;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["BreadcrumbList"].Value, FamousInventoriesPaths.Page),
            new BreadcrumbEntry(name, null),
        ];
        Metadata.OpenGraph.Card = new PageShareCard(text["ShareCard", name, Whole(Inventory.Value)].Value, Inventory.Items.Where(item => item.IsSkin).DefaultIfEmpty(Inventory.Face).Select(item => formatter.Priced(item.ImageKey, item.Price)));
        return Page();
    }

    /// <summary>Whole dollars: a sum of estimates has no cents.</summary>
    public static string Whole(decimal amount) => amount.ToString("$#,##0", CultureInfo.InvariantCulture);

    public static string WithSign(decimal amount) => (amount < 0m ? "\u2212" : "+") + Whole(Math.Abs(amount));

    /// <summary>
    /// The items of today at the prices of each day, from the first day on which enough of the total has a price: the dearest items have the
    /// shortest history. An item without a price on that day, such as a ruby, counts with its price of now on every day, so that the line ends
    /// at the total; when these are always too much of the total, or the days too few, there is no line.
    /// </summary>
    private async Task<IReadOnlyList<ChartPoint>> ReadPointsAsync(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var earliestDay = today.AddDays(-options.Value.GraphDays);
        var ordinary = Inventory.Items.Where(item => !item.IsVersion).ToList();
        var history = (await closes.GetAsync([.. ordinary.Select(item => item.VariantIdentifier).Distinct()], earliestDay, today.AddDays(-1), cancellationToken))
            .ToLookup(close => close.VariantIdentifier);

        var firstDay = today;
        var followed = new List<FamousItem>();
        var followedValue = 0m;
        foreach (var sameStart in ordinary.Where(item => history.Contains(item.VariantIdentifier)).GroupBy(item => history[item.VariantIdentifier].First().Date).OrderBy(group => group.Key))
        {
            followed.AddRange(sameStart);
            followedValue += sameStart.Sum(item => item.Value);
            if (followedValue >= Inventory.Value * options.Value.MinimumGraphPercent / 100m)
            {
                firstDay = sameStart.Key;
                break;
            }
        }

        var days = today.DayNumber - firstDay.DayNumber;
        if (days < options.Value.MinimumGraphDays)
        {
            return [];
        }

        var values = new decimal[days];
        Array.Fill(values, Inventory.Value - followed.Sum(item => item.Value));
        foreach (var item in followed)
        {
            var prices = history[item.VariantIdentifier].ToList();
            var next = 0;
            var price = prices[0].Price;
            for (var day = 0; day < values.Length; day++)
            {
                while (next < prices.Count && prices[next].Date <= firstDay.AddDays(day))
                {
                    price = prices[next++].Price;
                }

                values[day] += price * item.Quantity;
            }
        }

        return [.. values.Select((value, day) => new ChartPoint(firstDay.AddDays(day), decimal.Round(value))), new ChartPoint(today, decimal.Round(Inventory.Value))];
    }
}
