using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Roblox;

/// <summary><c>/roblox/</c>: well-known limited items, the dearest fruits of Blox Fruits and every limited item we follow.</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class RobloxModel(
    RobloxPriceStore store,
    IOptions<RobloxOptions> options,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter formatter,
    IStringLocalizer<RobloxModel> text) : PublicPageModel
{
    public const string PagePath = "/roblox/";
    public const string PageType = "Tool";

    private const int FruitsShown = 6;

    public IStringLocalizer<RobloxModel> Text => text;

    public IReadOnlyList<RobloxTile> WellKnown { get; private set; } = [];

    public IReadOnlyList<RobloxTile> Fruits { get; private set; } = [];

    public int FruitCount { get; private set; }

    public IReadOnlyList<RobloxTile> All { get; private set; } = [];

    public DateTimeOffset UpdatedAt { get; private set; }

    public void OnGet()
    {
        var limited = store.Items.Where(item => item is { Kind: RobloxItemKinds.Limited, Price: not null }).OrderByDescending(item => item.Price).ToList();
        var fruits = store.Items.Where(item => item is { Kind: RobloxItemKinds.BloxFruit, Price: not null }).OrderByDescending(item => item.Price).ToList();
        WellKnown = [.. options.Value.WellKnownItems.Select(slug => limited.Find(item => item.Slug == slug)).OfType<RobloxItem>().Select(TileOf)];
        Fruits = [.. fruits.Take(FruitsShown).Select(TileOf)];
        FruitCount = fruits.Count;
        All = [.. limited.Select(TileOf)];
        UpdatedAt = new DateTimeOffset(DateTime.SpecifyKind(store.Items.Min(item => item.ReadAtUtc), DateTimeKind.Utc));

        this.SetPageType(PageType);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle"].Value);
        Metadata.Description = text["PageDescription", limited.Count, RobloxItem.Robux(limited.Min(item => item.Price) ?? 0), RobloxItem.Robux(limited.Max(item => item.Price) ?? 0)].Value;
        Metadata.CanonicalPath = PagePath;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.ContentModifiedAtUtc = UpdatedAt.UtcDateTime;
        Metadata.Breadcrumb = [new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"), new BreadcrumbEntry(text["Name"].Value, null)];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
        Metadata.OpenGraph.Card = new PageShareCard(text["ShareCardTitle"].Value, WellKnown.Select(tile => new PageShareCardTile(tile.Picture, tile.Price)));
    }

    private RobloxTile TileOf(RobloxItem item) => new(
        item.Name,
        item.Kind == RobloxItemKinds.Limited ? item.Path : null,
        item.Picture,
        text["Robux", RobloxItem.Robux(item.Price!.Value)].Value,
        [text["About", formatter.FormatRobuxInDollars(item.Price.Value, options.Value)].Value]);
}
