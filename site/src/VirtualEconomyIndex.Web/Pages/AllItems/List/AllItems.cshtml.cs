using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.QueryParameters;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

namespace VirtualEconomyIndex.Web.Pages.AllItems.List;

/// <summary><c>/{game}/all-items/</c>: the Database, every served item of a game with its picture and price, by price or name, narrowed down by links, 500 per page (WEB-045).</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class AllItemsModel(
    IAllItemsPageQuery allItemsPageQuery,
    IPagePatternBuilder pagePatternBuilder,
    ICanonicalPathBuilder canonicalPathBuilder,
    IItemListNodeBuilder itemListNodeBuilder,
    AllItemsListBuilder list,
    GameFaces gameFaces,
    IDisplayFormatter formatter,
    IOptions<AllItemsListOptions> options,
    IStringLocalizer<AllItemsModel> text) : PublicPageModel
{
    /// <summary>The page of the read model; set when the page is served.</summary>
    public AllItemsPageReadModel? Read { get; private set; }

    /// <summary>The items of the page in rows, under letters in the order of names.</summary>
    public IReadOnlyList<AllItemsGroup> Groups { get; private set; } = [];

    /// <summary>A link to every letter in the order of names.</summary>
    public IReadOnlyList<AllItemsJump> Jumps { get; private set; } = [];

    /// <summary>The orders, as links.</summary>
    public IReadOnlyList<ChoiceItem> Orders { get; private set; } = [];

    /// <summary>The address of page 1 in the chosen order, which the pagination links extend.</summary>
    public string FirstPageUrl { get; private set; } = string.Empty;

    /// <summary>What the list can be narrowed down to.</summary>
    public IReadOnlyList<AllItemsChoiceGroup> Choices { get; private set; } = [];

    /// <summary>Whether something is chosen, so that items are left out.</summary>
    public bool IsFiltered { get; private set; }

    /// <summary>The number of items on all pages, "428 of 15,219" when something is chosen; empty for a game without items.</summary>
    public string CountText { get; private set; } = string.Empty;

    /// <summary>The address of the whole list.</summary>
    public string BarePath { get; private set; } = string.Empty;

    /// <summary>The hue of the head: the light of the game.</summary>
    public int LightHue { get; private set; } = GameFace.NeutralLightHue;

    /// <summary>The URL path of the game hub, which the empty state links to.</summary>
    public string GameHubPath { get; private set; } = string.Empty;

    /// <summary>The number of links on one page, from the options.</summary>
    public int PageSize => options.Value.PageSize;

    /// <summary>A text of the page in the words of the game; the arguments default to the name of the game.</summary>
    public string TextOf(string key, string? argument = null) => text.ForGame(key, Read!.Game.Slug, argument ?? Read.Game.Name, Read.Game.ShortName);

    public async Task<IActionResult> OnGetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        if (!PageNumberParser.TryParse(Request.Query, out var pageNumber) || !AllItemsAddress.TryRead(Request.Query, out var order, out var filter))
        {
            return NotFound();
        }

        // The choices first: they know the kinds of the game, so a made up kind reads nothing else.
        if (await allItemsPageQuery.GetChoicesAsync(gameSlug, filter, cancellationToken) is not { } choices
            || await allItemsPageQuery.GetAsync(gameSlug, order, filter, pageNumber, cancellationToken) is not { } page)
        {
            return NotFound();
        }

        Read = page;
        var barePath = $"/{page.Game.Slug}/all-items/";
        BarePath = barePath;
        FirstPageUrl = AllItemsAddress.Write(barePath, order, filter);
        ChoiceItem Order(string key, AllItemsSort sort) =>
            new(TextOf(key), AllItemsAddress.Write(barePath, sort, filter), order == sort, sort == AllItemsSort.PriceDescending && !filter.IsActive ? null : "nofollow");
        Orders = [Order("OrderPrice", AllItemsSort.PriceDescending), Order("OrderPriceLow", AllItemsSort.PriceAscending), Order("OrderName", AllItemsSort.Name)];
        GameHubPath = $"/{page.Game.Slug}/";
        this.SetGame(page.Game.Slug, page.Game.GameIdentifier);
        IsFiltered = filter.IsActive;
        var everyCount = choices.AllPriceSteps.Sum(step => step.Count);
        CountText = everyCount == 0 ? string.Empty
            : filter.IsActive ? text["CountOf", formatter.FormatCount(page.TotalCount, CountContext.Table), formatter.FormatCount(everyCount, CountContext.Table)].Value
            : formatter.FormatCount(everyCount, CountContext.Table);
        LightHue = (await gameFaces.GetAsync(cancellationToken)).GetValueOrDefault(gameSlug)?.LightHue ?? GameFace.NeutralLightHue;
        Groups = list.BuildGroups(page, order, choices);
        Choices = list.BuildChoices(choices, filter, choice => AllItemsAddress.Write(barePath, order, choice));
        Jumps = list.BuildJumps(page, number => number == 1
            ? FirstPageUrl
            : QueryHelpers.AddQueryString(FirstPageUrl, PageNumberParser.ParameterName, number.ToString(CultureInfo.InvariantCulture)));

        this.SetPageType(WebPageTypes.AllItems);
        Metadata.CacheTags.Add(CacheTags.Catalogue(page.Game.GameIdentifier));
        Metadata.CacheTags.Add(CacheTags.Prices(page.Game.GameIdentifier));
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(TextOf("PageTitle"), pageNumber);
        Metadata.Description = TextOf("PageDescription");
        Metadata.CanonicalPath = canonicalPathBuilder.Build(barePath, Request.Query);
        Metadata.IndexState = filter.IsActive ? IndexState.NoIndex : IndexState.Indexable;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(page.Game.Name, GameHubPath),
            new BreadcrumbEntry(TextOf("BreadcrumbAllItems"), null),
        ];
        Metadata.ContentModifiedAtUtc = page.ContentModifiedAtUtc;
        var entries = page.Items.Select(item => new ItemListEntry(item.Name, item.UrlPath)).ToList();
        foreach (var node in itemListNodeBuilder.Build(Metadata, TextOf("Heading"), page.TotalCount, entries, ((pageNumber - 1) * PageSize) + 1))
        {
            Metadata.StructuredData.Add(node);
        }

        Metadata.OpenGraph.Card = new PageShareCard(TextOf("Heading"), Groups.SelectMany(group => group.Tiles).Select(tile => new PageShareCardTile(tile.ImageKey, tile.PriceUnit is null ? tile.PriceText : $"{tile.PriceText} {tile.PriceUnit}")));
        return Page();
    }
}
