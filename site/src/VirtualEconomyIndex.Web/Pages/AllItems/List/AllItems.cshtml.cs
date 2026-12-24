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
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.QueryParameters;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

namespace VirtualEconomyIndex.Web.Pages.AllItems.List;

/// <summary><c>/{game}/all-items/</c>: every served item of a game as a wall of pictures with prices, the dearest first or by name, 500 per page (WEB-045).</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class AllItemsModel(
    IAllItemsPageQuery allItemsPageQuery,
    IPagePatternBuilder pagePatternBuilder,
    ICanonicalPathBuilder canonicalPathBuilder,
    IItemListNodeBuilder itemListNodeBuilder,
    AllItemsWallBuilder wall,
    IOptions<AllItemsListOptions> options,
    IStringLocalizer<AllItemsModel> text) : PublicPageModel
{
    /// <summary>The value of <c>sort</c> for the order of names; without it the dearest stand first.</summary>
    private const string NameSort = "name";

    /// <summary>The page of the read model; set when the page is served.</summary>
    public AllItemsPageReadModel? Read { get; private set; }

    /// <summary>The items of the page under their price steps or letters.</summary>
    public IReadOnlyList<AllItemsGroup> Groups { get; private set; } = [];

    /// <summary>A link to every price step or letter of the game.</summary>
    public IReadOnlyList<AllItemsJump> Jumps { get; private set; } = [];

    /// <summary>The two orders, as links.</summary>
    public IReadOnlyList<ChoiceItem> Orders { get; private set; } = [];

    /// <summary>The address of page 1 in the chosen order, which the pagination links extend.</summary>
    public string FirstPageUrl { get; private set; } = string.Empty;

    /// <summary>Whether the first item of the page is the dearest of the game, which stands larger than the others.</summary>
    public bool OpensWithDearest { get; private set; }

    /// <summary>The URL path of the game hub, which the empty state links to.</summary>
    public string GameHubPath { get; private set; } = string.Empty;

    /// <summary>The number of links on one page, from the options.</summary>
    public int PageSize => options.Value.PageSize;


    /// <summary>The visible breadcrumb trail.</summary>
    public IReadOnlyList<BreadcrumbEntry> Trail => Metadata.Breadcrumb;

    /// <summary>A text of the page in the words of the game; the arguments default to the name of the game.</summary>
    public string TextOf(string key, string? argument = null) => text.ForGame(key, Read!.Game.Slug, argument ?? Read.Game.Name, Read.Game.ShortName);

    public async Task<IActionResult> OnGetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        if (!PageNumberParser.TryParse(Request.Query, out var pageNumber))
        {
            return NotFound();
        }

        AllItemsSort order;
        switch (Request.Query[DataTableUrlBuilder.SortParameter].ToString())
        {
            case "":
                order = AllItemsSort.PriceDescending;
                break;
            case NameSort:
                order = AllItemsSort.Name;
                break;
            default:
                return NotFound();
        }

        var page = await allItemsPageQuery.GetAsync(gameSlug, order, pageNumber, cancellationToken);
        if (page is null)
        {
            return NotFound();
        }

        Read = page;
        var barePath = $"/{page.Game.Slug}/all-items/";
        var byNameUrl = QueryHelpers.AddQueryString(barePath, DataTableUrlBuilder.SortParameter, NameSort);
        FirstPageUrl = order == AllItemsSort.Name ? byNameUrl : barePath;
        Orders =
        [
            new ChoiceItem(TextOf("OrderPrice"), barePath, order == AllItemsSort.PriceDescending),
            new ChoiceItem(TextOf("OrderName"), byNameUrl, order == AllItemsSort.Name, "nofollow"),
        ];
        GameHubPath = $"/{page.Game.Slug}/";
        this.SetGame(page.Game.Slug, page.Game.GameIdentifier);
        Groups = wall.BuildGroups(page, order);
        Jumps = wall.BuildJumps(page, order, PageSize, number => number == 1
            ? FirstPageUrl
            : QueryHelpers.AddQueryString(FirstPageUrl, PageNumberParser.ParameterName, number.ToString(CultureInfo.InvariantCulture)));
        OpensWithDearest = order == AllItemsSort.PriceDescending && pageNumber == 1 && Groups is [{ Tiles: [{ ImageKey: not null }, ..] }, ..];

        this.SetPageType(WebPageTypes.AllItems);
        Metadata.CacheTags.Add(CacheTags.Catalogue(page.Game.GameIdentifier));
        Metadata.CacheTags.Add(CacheTags.Prices(page.Game.GameIdentifier));
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(TextOf("PageTitle"), pageNumber);
        Metadata.Description = TextOf("PageDescription");
        Metadata.CanonicalPath = canonicalPathBuilder.Build(barePath, Request.Query);
        Metadata.IndexState = IndexState.Indexable;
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
