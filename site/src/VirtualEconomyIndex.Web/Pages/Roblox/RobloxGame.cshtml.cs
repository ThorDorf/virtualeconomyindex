using Microsoft.AspNetCore.Mvc;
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

/// <summary>What a game sells under one heading, dearest first.</summary>
public sealed record RobloxGroup(string Name, IReadOnlyList<RobloxTile> Items);

/// <summary><c>/roblox/{game}/</c>: what things cost in one game inside Roblox, such as every permanent fruit of Blox Fruits.</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class RobloxGameModel(
    RobloxPriceStore store,
    IOptions<RobloxOptions> options,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter formatter,
    IStringLocalizer<RobloxGameModel> text) : PublicPageModel
{
    private const int OtherGamesShown = 6;

    public IStringLocalizer<RobloxGameModel> Text => text;

    public RobloxItem Game { get; private set; } = null!;

    public IReadOnlyList<RobloxGroup> Groups { get; private set; } = [];

    public IReadOnlyList<RobloxTile> OtherGames { get; private set; } = [];

    /// <summary>What everything with a price in Robux costs together, in Robux.</summary>
    public string Sum { get; private set; } = string.Empty;

    public string SumNote { get; private set; } = string.Empty;

    public string Source { get; private set; } = string.Empty;

    /// <summary>The page of the source, where its owner asks for a link.</summary>
    public string? SourceAddress { get; private set; }

    public bool HasMoney { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public IActionResult OnGet(string game)
    {
        var games = store.Items.Where(item => item.Kind == RobloxItemKinds.Game).ToList();
        var sold = store.Items.Where(item => item.Kind == game && item.Group is not null && item.Price is not null).ToList();
        if (sold.Count == 0 || games.Find(item => item.Slug == game) is not { } found)
        {
            return NotFound();
        }

        Game = found;

        // The headings keep the order of the price file.
        Groups = [.. sold.GroupBy(item => item.Group!).Select(group => new RobloxGroup(group.Key, [.. group.OrderByDescending(item => item.Price).Select(TileOf)]))];
        OtherGames = [.. games.Where(item => item.Slug != game).Take(OtherGamesShown).Select(item => RobloxTile.OfGame(item, store, text["Prices"].Value))];
        HasMoney = sold.Exists(item => item.Money is not null);
        var inRobux = sold.Where(item => item.Unit is null).ToList();
        var sum = inRobux.Sum(item => item.Price!.Value);
        Sum = RobloxItem.Robux(sum);
        SumNote = TextOf("SumNote", game, formatter.FormatRobuxInDollars(sum, options.Value));
        Source = TextOf("Source", game);
        SourceAddress = text[$"SourceAddress.{game}"] is { ResourceNotFound: false } address ? address.Value : null;
        UpdatedAt = new DateTimeOffset(DateTime.SpecifyKind(sold.Min(item => item.ReadAtUtc), DateTimeKind.Utc));

        this.SetPageType(RobloxModel.PageType);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(TextOf("PageTitle", game, found.Name));
        Metadata.Description = TextOf("PageDescription", game, found.Name, sold.Count, RobloxItem.Robux(inRobux.Min(item => item.Price!.Value)), RobloxItem.Robux(inRobux.Max(item => item.Price!.Value)));
        Metadata.CanonicalPath = found.Path;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.ContentModifiedAtUtc = UpdatedAt.UtcDateTime;
        Metadata.Breadcrumb = [new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"), new BreadcrumbEntry(text["Roblox"].Value, RobloxModel.PagePath), new BreadcrumbEntry(found.Name, null)];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
        Metadata.OpenGraph.Card = new PageShareCard(text["Heading", found.Name].Value, Groups[0].Items.Select(tile => new PageShareCardTile(tile.Picture, tile.Price)));
        return Page();
    }

    /// <summary>The text written for this game, or the one for every game.</summary>
    private string TextOf(string key, string game, params object[] values)
    {
        var own = text[$"{key}.{game}", values];
        return own.ResourceNotFound ? text[key, values].Value : own.Value;
    }

    private RobloxTile TileOf(RobloxItem item)
    {
        if (item.Unit is { } unit)
        {
            return new RobloxTile(item.Name, null, item.Picture, $"{RobloxItem.AsPlayersSay(item.Price!.Value)} {unit}", [RobloxItem.Robux(item.Price.Value)]);
        }

        var dollars = text["About", formatter.FormatRobuxInDollars(item.Price!.Value, options.Value)].Value;
        return new RobloxTile(
            item.Name,
            null,
            item.Picture,
            text["Robux", RobloxItem.Robux(item.Price.Value)].Value,
            item.Money is { } money ? [dollars, text["Money", RobloxItem.Robux(money)].Value] : [dollars]);
    }
}
