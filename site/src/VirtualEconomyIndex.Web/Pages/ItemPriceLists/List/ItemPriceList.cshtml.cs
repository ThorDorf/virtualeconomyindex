using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.ItemShowroom;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.Board;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.Spells;
using VirtualEconomyIndex.Web.Pages.Items.LastingFlips;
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
    ExchangeBoardBuilder boardBuilder,
    LastingFlipsBuilder flipsBuilder,
    ItemPriceListMethodComparer methodComparer,
    ItemPriceListRecipeComparisonBuilder recipeComparisonBuilder,
    ItemPriceListShowroomBuilder showroomBuilder,
    SpellCostsBuilder spellCostsBuilder,
    IItemPictureColour pictureColour,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter formatter,
    IOptions<ItemPriceListOptions> options,
    IStringLocalizer<ItemPriceListModel> text) : PublicPageModel
{
    private const int NextStageCount = 2;

    public ItemPriceListView View { get; private set; } = null!;

    /// <summary>The most traded items as a board in place of the table; null for a list of named items.</summary>
    public ExchangeBoardContent? Board { get; private set; }

    /// <summary>The flips that held, below the board; null for another list or game.</summary>
    public LastingFlipsContent? Flips { get; private set; }

    /// <summary>What an hour of casting costs with the runes of the list; null for another list.</summary>
    public SpellCostsContent? SpellCosts { get; private set; }

    /// <summary>The training methods side by side; null for a list without them.</summary>
    public ItemPriceListMethodComparison? Methods { get; private set; }

    /// <summary>The famous items that open the page in place of <see cref="ItemPriceListView.Stage"/>; usually null.</summary>
    public ItemShowroomContent? Showroom { get; private set; }

    /// <summary>The items on tiles in their own colours, the ones with a picture first, by price; usually empty.</summary>
    public IReadOnlyList<IReadOnlyList<ItemGraphTileContent>> TileGroups { get; private set; } = [];

    /// <summary>The days the lines of the tiles cover.</summary>
    public int ChangeWindowDays { get; private set; }

    /// <summary>The experience of the highest level, by which the level bar scales the costs.</summary>
    public int ExperienceForHighestLevel { get; private set; }

    public string TableHeading { get; private set; } = string.Empty;

    public string Heading { get; private set; } = string.Empty;

    /// <summary>Two other lists of the game to go on with.</summary>
    public IReadOnlyList<StageContent> NextStages { get; private set; } = [];

    /// <summary>How the figures are made, in short paragraphs.</summary>
    public IReadOnlyList<string> Notes { get; private set; } = [];

    /// <summary>The game, by which the texts are chosen.</summary>
    public string GameSlug { get; private set; } = string.Empty;

    /// <summary>The page of the source of the prices.</summary>
    public string SourceUrl { get; private set; } = string.Empty;

    /// <summary>True for <c>?columns=all</c>: a narrow screen shows every column and scrolls sideways.</summary>
    public bool ShowAllColumns { get; private set; }

    /// <summary>The first this many methods of a long table are open, the others folded.</summary>
    public int OpenMethodRows => options.Value.OpenMethodRows;

    public IStringLocalizer<ItemPriceListModel> Text => text;

    public async Task<IActionResult> OnGetAsync(string gameSlug, string listSlug, string? columns, CancellationToken cancellationToken)
    {
        var list = await reader.ReadAsync(gameSlug, listSlug, cancellationToken);
        if (list is null)
        {
            return NotFound();
        }

        View = viewBuilder.Build(gameSlug, listSlug, list);
        Board = boardBuilder.Build(gameSlug, listSlug, list);
        Flips = Board is null ? null : await flipsBuilder.BuildAsync(gameSlug, isExcerpt: false, cancellationToken);
        SpellCosts = await spellCostsBuilder.BuildAsync(gameSlug, listSlug, cancellationToken);
        Methods = await methodComparer.CompareAsync(gameSlug, listSlug, list, cancellationToken);
        if (Methods?.Lead is { } lead)
        {
            var stage = recipeComparisonBuilder.WithLead(View.Stage, lead) with
            {
                ActionText = lead.Item.UrlPath is null ? null : text["StageItemLink", lead.Item.Name].Value,
                ActionUrl = lead.Item.UrlPath,
            };
            View = View with { Stage = stage };
        }

        var tableHeading = text[listSlug + ".TableHeading"];
        TableHeading = tableHeading.ResourceNotFound ? text["TableHeading"].Value : tableHeading.Value;
        ShowAllColumns = columns == DataTableUrlBuilder.AllColumnsValue;
        Heading = text.ForGame(listSlug + ".Heading", gameSlug);
        var lastDate = new DateTimeOffset(list.LastDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var game = options.Value.Games[gameSlug];
        GameSlug = gameSlug;
        ExperienceForHighestLevel = game.ExperienceForHighestLevel;
        NextStages = await BuildNextStagesAsync(gameSlug, listSlug, game, cancellationToken);
        var listNote = text.ForGame(listSlug + ".Note", gameSlug, game.Lists[listSlug].ExperienceMultiplier, game.ExperienceForHighestLevel.ToString("N0", CultureInfo.InvariantCulture));
        SourceUrl = game.SourceUrl;
        Notes =
        [
            text.ForGame("NotePrices", gameSlug, formatter.FormatDate(lastDate), game.ChangeWindowDaysOf(listSlug)),
            text.ForGame("NoteTrades", gameSlug, options.Value.VolumeWindowDays),
            .. listNote == listSlug + ".Note" ? Array.Empty<string>() : [listNote],
        ];

        ChangeWindowDays = game.ChangeWindowDaysOf(listSlug);
        TileGroups = game.Lists[listSlug].HasTiles ? BuildTileGroups(gameSlug, list) : [];

        this.SetPageType(WebPageTypes.ItemList);
        this.SetGame(gameSlug, list.GameIdentifier);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text.ForGame(listSlug + ".PageTitle", gameSlug));
        Metadata.Description = Methods?.Lead is { Cost: > 0m } cheapest
            ? text["LeadDescription", text.ForGame(listSlug + ".Choice", gameSlug), View.Stage.Number!, list.GameName, cheapest.Title].Value
            : text.ForGame(listSlug + ".PageDescription", gameSlug);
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
        View = View with { Stage = View.Stage with { Trail = [.. Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path))] } };
        if (game.Showroom?.ListSlug == listSlug)
        {
            Showroom = await showroomBuilder.BuildAsync(gameSlug, new StageContent(string.Empty, Kind: View.Stage.Name, Trail: View.Stage.Trail, Choices: View.Stage.Choices, ChoicesLabel: View.Stage.ChoicesLabel), cancellationToken);
        }

        Metadata.OpenGraph.Card = new PageShareCard(Heading, list.Rows.Select(row => formatter.Priced(row.ImageSourceUrl, row.Price)));
        return Page();
    }

    private List<IReadOnlyList<ItemGraphTileContent>> BuildTileGroups(string gameSlug, ItemPriceListReadModel list) =>
        [.. list.Rows
            .Where(row => row.UrlPath is not null)
            .OrderByDescending(row => row.Price)
            .Select(row => new ItemGraphTileContent(
                row.Name,
                row.UrlPath!,
                row.ImageSourceUrl,
                pictureColour.GetHueStep(row.ImageSourceUrl, gameSlug),
                row.Price,
                row.ChangeWindowPercent,
                [.. row.Closes.Select(close => close.Price)]))
            .GroupBy(tile => tile.ImageKey is null)
            .OrderBy(group => group.Key)
            .Select(group => group.ToList())];

    /// <summary>The lists that follow this one, starting over at the first; the reader caches them for their own pages too.</summary>
    private async Task<IReadOnlyList<StageContent>> BuildNextStagesAsync(string gameSlug, string listSlug, ItemPriceListGameOptions game, CancellationToken cancellationToken)
    {
        var sortOrder = game.Lists[listSlug].SortOrder;
        var nextSlugs = game.Lists
            .Where(other => other.Key != listSlug)
            .OrderBy(other => other.Value.SortOrder < sortOrder)
            .ThenBy(other => other.Value.SortOrder)
            .Select(other => other.Key)
            .Take(NextStageCount);
        var stages = new List<StageContent>();
        foreach (var nextSlug in nextSlugs)
        {
            if (await reader.ReadAsync(gameSlug, nextSlug, cancellationToken) is { Rows.Count: > 0 } next)
            {
                var stage = viewBuilder.BuildNextStage(gameSlug, nextSlug, next);
                if ((await methodComparer.CompareAsync(gameSlug, nextSlug, next, cancellationToken))?.Lead is { } lead)
                {
                    stage = recipeComparisonBuilder.WithLead(stage, lead);
                }

                stages.Add(stage);
            }
        }

        // One stage alone would leave half of the pair empty.
        return stages.Count == NextStageCount ? stages : [];
    }
}
