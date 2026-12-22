using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>
/// <c>/{game}/prices/{list}/</c>: the most traded items of a game, or the prices of a group of items such as the bones that train
/// Prayer. All lists share one table and one chart; the lists are configuration. A game that is not released has no pages.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class ItemPriceListModel(
    ItemPriceListReader reader,
    ItemPriceListViewBuilder viewBuilder,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter formatter,
    IOptions<ItemPriceListOptions> options,
    IStringLocalizer<ItemPriceListModel> text) : PublicPageModel
{
    public ItemPriceListView View { get; private set; } = null!;

    public string Heading { get; private set; } = string.Empty;

    public string Introduction { get; private set; } = string.Empty;

    /// <summary>How the figures are made, in short paragraphs.</summary>
    public IReadOnlyList<string> Notes { get; private set; } = [];

    public string GameSlug { get; private set; } = string.Empty;

    /// <summary>The page about the source of the prices.</summary>
    public string SourceUrl { get; private set; } = string.Empty;

    /// <summary>True for <c>?columns=all</c>: a narrow screen shows every column and scrolls sideways.</summary>
    public bool ShowAllColumns { get; private set; }

    public IStringLocalizer<ItemPriceListModel> Text => text;

    public async Task<IActionResult> OnGetAsync(string gameSlug, string listSlug, string? columns, CancellationToken cancellationToken)
    {
        var list = await reader.ReadAsync(gameSlug, listSlug, cancellationToken);
        if (list is null)
        {
            return NotFound();
        }

        View = viewBuilder.Build(gameSlug, listSlug, list);
        ShowAllColumns = columns == DataTableUrlBuilder.AllColumnsValue;
        Heading = text.ForGame(listSlug + ".Heading", gameSlug);
        Introduction = text.ForGame(listSlug + ".Introduction", gameSlug);
        var lastDate = new DateTimeOffset(list.LastDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var game = options.Value.Games[gameSlug];
        var listNote = text.ForGame(listSlug + ".Note", gameSlug, game.Lists[listSlug].ExperienceMultiplier, game.ExperienceForHighestLevel.ToString("N0", CultureInfo.InvariantCulture));
        SourceUrl = game.SourceUrl;
        GameSlug = gameSlug;
        Notes =
        [
            text.ForGame("NotePrices", gameSlug, formatter.FormatDate(lastDate)),
            text.ForGame("NoteTrades", gameSlug, options.Value.VolumeWindowDays),
            .. listNote == listSlug + ".Note" ? Array.Empty<string>() : [listNote],
        ];

        this.SetPageType(WebPageTypes.ItemList);
        this.SetGame(gameSlug, list.GameIdentifier);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text.ForGame(listSlug + ".PageTitle", gameSlug));
        Metadata.Description = text.ForGame(listSlug + ".PageDescription", gameSlug);
        Metadata.CanonicalPath = ItemPriceListReader.PathOf(gameSlug, listSlug);
        Metadata.IndexState = list.Rows.Count > 0 ? IndexState.Indexable : IndexState.NoIndex;
        Metadata.ContentModifiedAtUtc = lastDate.UtcDateTime;
        Metadata.CacheTags.Add(CacheTags.Catalogue(list.GameIdentifier));
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(list.GameName, $"/{gameSlug}/"),
            new BreadcrumbEntry(text.ForGame(listSlug + ".LinkText", gameSlug), null),
        ];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
        return Page();
    }
}
