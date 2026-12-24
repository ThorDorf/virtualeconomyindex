using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Features.ServedLinks;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;

namespace VirtualEconomyIndex.Web.Pages.PrimeSets;

/// <summary><c>/warframe/when-to-sell-a-prime-set/</c>: what every prime Warframe set cost when it was vaulted, three months and a year later.</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class WhenToSellPrimeSetModel(
    PrimeSetPrices prices,
    ServedPages servedPages,
    TimeProvider timeProvider,
    IPagePatternBuilder pagePatternBuilder,
    IOptions<PrimeSetOptions> options,
    IStringLocalizer<WhenToSellPrimeSetModel> text) : PublicPageModel
{
    public const string Path = "/warframe/when-to-sell-a-prime-set/";
    public const string GameSlug = "warframe";

    public IStringLocalizer<WhenToSellPrimeSetModel> Text => text;

    public PrimeSetPrices Prices => prices;

    public PrimeSet Opening { get; private set; } = null!;

    /// <summary>The eight sets are announced for a few weeks; afterwards the page no longer names them.</summary>
    public bool ShowsReturning { get; private set; }

    /// <summary>How much the sets that came back for good lost, the middle one.</summary>
    public decimal LossOfReturned { get; private set; }

    private readonly Dictionary<string, string> itemPaths = new(StringComparer.Ordinal);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Opening = prices.Vaulted.FirstOrDefault(set => set.Slug == options.Value.OpeningSet) ?? prices.Vaulted[0];
        ShowsReturning = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime) <= prices.ReturnUntil;
        LossOfReturned = PrimeSetPrices.Middle(prices.ReturnedForGood.Select(set => set.Before - set.After)) ?? 0m;
        foreach (var slug in prices.Vaulted.Select(set => set.Slug).Concat(prices.ReturnedForGood.Select(set => set.Slug)).Concat(prices.Returning.Select(set => set.Slug)).Distinct())
        {
            if (await servedPages.ResolveAsync(ItemPageBodyBuilder.ItemPath(GameSlug, slug), cancellationToken) is { } path)
            {
                itemPaths[slug] = path;
            }
        }

        this.SetPageType(WebPageTypes.ItemList);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle"].Value);
        Metadata.Description = text["PageDescription", prices.AfterThreeMonths.Rose, prices.AfterThreeMonths.Count, Whole(prices.AfterThreeMonths.Gain)].Value;
        Metadata.CanonicalPath = Path;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.ContentModifiedAtUtc = prices.LastDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["BreadcrumbGame"].Value, $"/{GameSlug}/"),
            new BreadcrumbEntry(text["Breadcrumb"].Value, null),
        ];
        Metadata.OpenGraph.Card = new PageShareCard(
            text["ShareCardTitle"].Value,
            prices.Vaulted.Where(set => set.AfterThreeMonths is not null)
                .OrderByDescending(set => set == Opening)
                .Select(set => new PageShareCardTile(PictureOf(set.Picture), text["Arrow", Whole(set.AtVaulting), Whole(set.AfterThreeMonths!.Value)].Value)));
        return Page();
    }

    public IReadOnlyList<BreadcrumbItem> Trail => [.. Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path))];

    public string PictureOf(string picture) => options.Value.PictureAddress + picture;

    /// <summary>The item page of a set, or null when it does not answer.</summary>
    public string? PathOf(string slug) => itemPaths.GetValueOrDefault(slug);

    public static string Whole(decimal platinum) => Math.Round(platinum, 0, MidpointRounding.AwayFromZero).ToString("N0", CultureInfo.InvariantCulture);

    public static string Month(DateOnly day) => day.ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    public static string Day(DateOnly day) => day.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
}
