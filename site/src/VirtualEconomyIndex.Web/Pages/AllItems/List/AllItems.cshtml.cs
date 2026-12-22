using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.QueryParameters;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

namespace VirtualEconomyIndex.Web.Pages.AllItems.List;

/// <summary><c>/{game}/all-items/</c>: every indexable item page of a game, alphabetically, 500 links per page (WEB-045).</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class AllItemsModel(
    IAllItemsPageQuery allItemsPageQuery,
    IPagePatternBuilder pagePatternBuilder,
    ICanonicalPathBuilder canonicalPathBuilder,
    IItemListNodeBuilder itemListNodeBuilder,
    IDisplayFormatter displayFormatter,
    IOptions<AllItemsListOptions> options,
    IStringLocalizer<AllItemsModel> text) : PublicPageModel
{
    /// <summary>The page of the read model; set when the page is served.</summary>
    public AllItemsPageReadModel? Read { get; private set; }

    /// <summary>The links of the page, grouped by the first letter of their names.</summary>
    public IReadOnlyList<AllItemsLetterGroup> Groups { get; private set; } = [];

    /// <summary>The URL path of page 1, which the pagination links extend.</summary>
    public string BarePath { get; private set; } = string.Empty;

    /// <summary>The URL path of the game hub, which the empty state links to.</summary>
    public string GameHubPath { get; private set; } = string.Empty;

    /// <summary>The number of links on one page, from the options.</summary>
    public int PageSize => options.Value.PageSize;

    /// <summary>The total count of listed items, formatted for display.</summary>
    public string TotalCountText { get; private set; } = string.Empty;

    /// <summary>The visible breadcrumb trail.</summary>
    public IReadOnlyList<BreadcrumbEntry> Trail => Metadata.Breadcrumb;

    /// <summary>A text of the page in the words of the game; the arguments default to the name of the game.</summary>
    public string TextOf(string key, string? argument = null) => text.ForGame(key, Read!.Game.Slug, argument ?? Read.Game.Name);

    public async Task<IActionResult> OnGetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        if (!PageNumberParser.TryParse(Request.Query, out var pageNumber))
        {
            return NotFound();
        }

        var page = await allItemsPageQuery.GetAsync(gameSlug, pageNumber, cancellationToken);
        if (page is null)
        {
            return NotFound();
        }

        Read = page;
        BarePath = $"/{page.Game.Slug}/all-items/";
        GameHubPath = $"/{page.Game.Slug}/";
        Groups = GroupByLetter(page.Items);
        TotalCountText = string.Format(
            CultureInfo.InvariantCulture,
            TextOf("TotalCountFormat", "{0}"),
            displayFormatter.FormatCount(page.TotalCount, CountContext.Table));

        this.SetPageType(WebPageTypes.AllItems);
        this.SetGame(page.Game.Slug, page.Game.GameIdentifier);
        Metadata.CacheTags.Add(CacheTags.Catalogue(page.Game.GameIdentifier));
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(TextOf("PageTitle"), pageNumber);
        Metadata.Description = TextOf("PageDescription");
        Metadata.CanonicalPath = canonicalPathBuilder.Build(BarePath, Request.Query);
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

        return Page();
    }

    /// <summary>A text that names the game of the page.</summary>
    public string GameText(string key) => text[key, Read!.Game.Name, Read.Game.ShortName].Value;

    /// <summary>The first letter in upper case; names that start with no letter share <see cref="AllItemsLetterGroup.OtherLetter"/>.</summary>
    private static List<AllItemsLetterGroup> GroupByLetter(IEnumerable<AllItemsPageItemReadModel> items)
    {
        return items
            .GroupBy(item => LetterOf(item.Name), StringComparer.Ordinal)
            .Select(group => new AllItemsLetterGroup(group.Key, group.ToList()))
            .ToList();
    }

    private static string LetterOf(string name)
    {
        // The star of knives and gloves is not part of the alphabet.
        var letters = name.TrimStart('★', ' ');
        var first = letters.Length > 0 ? letters[0] : ' ';
        return char.IsLetter(first)
            ? char.ToUpperInvariant(first).ToString()
            : AllItemsLetterGroup.OtherLetter;
    }
}
