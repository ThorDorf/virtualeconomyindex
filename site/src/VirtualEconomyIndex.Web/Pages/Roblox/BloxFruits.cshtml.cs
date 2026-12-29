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

/// <summary>The fruits of one rarity, dearest first.</summary>
public sealed record BloxFruitGroup(string Rarity, IReadOnlyList<RobloxTile> Fruits);

/// <summary><c>/roblox/blox-fruits/</c>: what every permanent fruit and game pass of Blox Fruits costs.</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class BloxFruitsModel(
    RobloxPriceStore store,
    IOptions<RobloxOptions> options,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter formatter,
    IStringLocalizer<BloxFruitsModel> text) : PublicPageModel
{
    public const string PagePath = "/roblox/blox-fruits/";

    public IStringLocalizer<BloxFruitsModel> Text => text;

    public IReadOnlyList<BloxFruitGroup> Groups { get; private set; } = [];

    public IReadOnlyList<RobloxTile> Passes { get; private set; } = [];

    public int FruitCount { get; private set; }

    public string SumOfFruits { get; private set; } = string.Empty;

    public string SumInDollars { get; private set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; private set; }

    public void OnGet()
    {
        var sold = store.Items.Where(item => item.Kind != RobloxItemKinds.Limited && item.Price is not null).OrderByDescending(item => item.Price).ToList();
        var fruits = sold.Where(item => item.Kind == RobloxItemKinds.BloxFruit).ToList();
        Groups = [.. fruits.GroupBy(item => item.Rarity!).Select(group => new BloxFruitGroup(group.Key, [.. group.Select(TileOf)]))];
        Passes = [.. sold.Where(item => item.Kind == RobloxItemKinds.BloxFruitsPass).Select(TileOf)];
        FruitCount = fruits.Count;
        var sum = fruits.Sum(item => item.Price!.Value);
        SumOfFruits = RobloxItem.Robux(sum);
        SumInDollars = formatter.FormatRobuxInDollars(sum, options.Value);
        UpdatedAt = new DateTimeOffset(DateTime.SpecifyKind(store.Items.Where(item => item.Kind != RobloxItemKinds.Limited).Min(item => item.ReadAtUtc), DateTimeKind.Utc));

        this.SetPageType(RobloxModel.PageType);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle"].Value);
        Metadata.Description = text["PageDescription", fruits.Count, RobloxItem.Robux(fruits[^1].Price!.Value), RobloxItem.Robux(fruits[0].Price!.Value)].Value;
        Metadata.CanonicalPath = PagePath;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.ContentModifiedAtUtc = UpdatedAt.UtcDateTime;
        Metadata.Breadcrumb = [new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"), new BreadcrumbEntry(text["Roblox"].Value, RobloxModel.PagePath), new BreadcrumbEntry(text["Name"].Value, null)];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
        Metadata.OpenGraph.Card = new PageShareCard(text["ShareCardTitle"].Value, Groups[0].Fruits.Select(tile => new PageShareCardTile(tile.Picture, tile.Price)));
    }

    private RobloxTile TileOf(RobloxItem item)
    {
        var dollars = text["About", formatter.FormatRobuxInDollars(item.Price!.Value, options.Value)].Value;
        return new RobloxTile(
            item.Name,
            null,
            item.Picture,
            text["Robux", RobloxItem.Robux(item.Price.Value)].Value,
            item.Money is { } money ? [dollars, text["Money", RobloxItem.Robux(money)].Value] : [dollars]);
    }
}
