using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Movers.List;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

namespace VirtualEconomyIndex.Web.Pages.Movers.Overview;

/// <summary>
/// <c>/movers/</c>, "What moved today": the largest rises and falls of the last 24 hours in every released game, or of the last 7 or 30 days in a game that was quiet (product
/// specification section 3.9; address: owner decision of 2026-12-22). The rows are those of the stored lists of the games.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class MoversOverviewModel(
    IMoversOverviewQuery overviewQuery,
    IPageIndexStateResolver indexStateResolver,
    IPagePatternBuilder pagePatternBuilder,
    IItemListNodeBuilder itemListNodeBuilder,
    IDisplayFormatter displayFormatter,
    IItemPictureColour pictureColour,
    MarketMapBuilder marketMapBuilder,
    IOptions<MoversListOptions> options,
    IStringLocalizer<MoversOverviewModel> text) : PublicPageModel
{
    public const string PagePath = "/movers/";

    /// <summary>The opening of the page: the largest rise of the day.</summary>
    public StageContent Stage { get; private set; } = null!;

    public IReadOnlyList<MoversOverviewGame> Games { get; private set; } = [];

    /// <summary>The way to each game of the page; empty while there is one game.</summary>
    public IReadOnlyList<ChoiceItem> GameChoices => Games.Count < 2 ? [] : [.. Games.Select(game => new ChoiceItem(game.Name, "#" + game.SectionIdentifier, false))];

    public string MethodologyPath => options.Value.MethodologyPath;

    public IStringLocalizer<MoversOverviewModel> Text => text;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var overview = await overviewQuery.GetAsync(options.Value.OverviewItemsPerDirection, options.Value.OverviewWallItemCount, cancellationToken);
        var games = new List<MoversOverviewGame>();
        foreach (var game in overview.Games)
        {
            games.Add(new MoversOverviewGame(
                game.Slug,
                game.Name,
                [.. game.Gainers.Select(item => CardOf(game, item))],
                [.. game.Losers.Select(item => CardOf(game, item))],
                WallOf(game),
                game.WindowKey,
                await LinksOfAsync(game, cancellationToken)));
        }

        Games = games;
        FillMetadata(overview);
        Stage = BuildStage(overview);
    }

    private static string PathOf(MoversOverviewGameReadModel game, MoversOverviewItemReadModel item) =>
        item.ContainerPagePath ?? ItemPageBodyBuilder.ItemPath(game.Slug, item.ItemSlug);

    private ItemGridEntry CardOf(MoversOverviewGameReadModel game, MoversOverviewItemReadModel item) => new(
        item.ItemName,
        PathOf(game, item),
        item.ImageSourceUrl,
        item.Price,
        item.ChangePercent,
        text["Window." + game.WindowKey].Value,
        Note: VariantLabels.Shown(item.VariantLabel),
        Tint: pictureColour.GetHueStep(item.ImageSourceUrl, game.Slug),
        CurrencyCode: game.NativeCurrencyCode);

    /// <summary>The longest window of the page once no game has one of 24 hours, so that "today" is never untrue.</summary>
    private static string WindowOf(MoversOverviewReadModel overview) =>
        overview.Games.Count == 0 || overview.Games.Any(game => game.WindowKey == MoversWindowKeys.Hours24)
            ? MoversWindowKeys.Hours24
            : MoversWindowKeys.All.Last(key => overview.Games.Any(game => game.WindowKey == key));

    private static string HeadingKey(MoversOverviewReadModel overview) => "Heading." + WindowOf(overview);

    private bool HasWall(MoversOverviewGameReadModel game) => game.WallItems.Count >= options.Value.OverviewWallItemCount;

    private string NameOf(MoversOverviewItemReadModel item) =>
        VariantLabels.Shown(item.VariantLabel) is { } label ? text["ItemWithVariant", item.ItemName, label].Value : item.ItemName;

    private MarketMapModel? WallOf(MoversOverviewGameReadModel game) => !HasWall(game)
        ? null
        : new MarketMapModel(
            [
                .. game.WallItems.Select(item => marketMapBuilder.CreateTile(
                    NameOf(item),
                    PathOf(game, item),
                    item.ImageSourceUrl,
                    item.ChangePercent,
                    displayFormatter.FormatShortPrice(item.Price, game.NativeCurrencyCode))),
            ],
            [],
            text[game.NativeCurrencyCode is null ? "WallCaption" : "WallCaptionTraded", text["Window." + game.WindowKey].Value].Value,
            Identifier: MoversOverviewGame.SectionPrefix + game.Slug,
            Heading: game.Name);

    private async Task<List<MoversOverviewLink>> LinksOfAsync(MoversOverviewGameReadModel game, CancellationToken cancellationToken)
    {
        var links = new List<MoversOverviewLink>();
        await AddIfServedAsync(text["AllGainers"].Value, MoversPaths.Gainers(game.Slug), game.WindowKey);
        await AddIfServedAsync(text["AllLosers"].Value, MoversPaths.Losers(game.Slug), game.WindowKey);
        links.Add(new MoversOverviewLink(text["GameLink", game.Name].Value, $"/{game.Slug}/"));
        return links;

        async Task AddIfServedAsync(string linkText, string path, string windowKey)
        {
            if (await indexStateResolver.ResolveAsync(path, cancellationToken) != IndexState.Hidden)
            {
                links.Add(new MoversOverviewLink(linkText, windowKey == MoversWindowKeys.Hours24 ? path : $"{path}?{MoversPageModelBase.WindowParameter}={windowKey}"));
            }
        }
    }

    /// <summary>The largest rise of an item with a picture leads the page, else the largest of all.</summary>
    private StageContent BuildStage(MoversOverviewReadModel overview)
    {
        var stage = new StageContent(
            text[HeadingKey(overview)].Value,
            UpdatedAt: overview.CalculatedAtUtc is { } calculated ? new DateTimeOffset(calculated, TimeSpan.Zero) : null,
            Trail: [.. Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path))]);
        var largest = overview.Games
            .SelectMany(game => game.Gainers.Take(1).Select(item => (Game: game, Item: item)))
            .OrderBy(rise => string.IsNullOrWhiteSpace(rise.Item.ImageSourceUrl))
            .ThenByDescending(rise => rise.Item.ChangePercent)
            .FirstOrDefault();
        if (largest.Item is not { } item)
        {
            return stage;
        }

        var name = NameOf(item);
        return stage with
        {
            ImageKey = string.IsNullOrWhiteSpace(item.ImageSourceUrl) ? null : item.ImageSourceUrl,
            ImageAlternativeText = name,
            Tint = pictureColour.GetHueStep(item.ImageSourceUrl, largest.Game.Slug),
            Number = displayFormatter.FormatChangePercent(item.ChangePercent),
            Note = text["StageNote", name, largest.Game.Name, displayFormatter.FormatPrice(item.Price, largest.Game.NativeCurrencyCode), text["Window." + largest.Game.WindowKey].Value].Value,
            ActionText = text["StageAction"].Value,
            ActionUrl = PathOf(largest.Game, item),
        };
    }

    private void FillMetadata(MoversOverviewReadModel overview)
    {
        this.SetPageType(WebPageTypes.Movers);
        Metadata.CacheTags.Add(CacheTags.PricesAll);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle." + WindowOf(overview)].Value);
        Metadata.Description = text["PageDescription"].Value;
        Metadata.CanonicalPath = PagePath;
        Metadata.IndexState = overview.Games.Count > 0 ? IndexState.Indexable : IndexState.NoIndex;
        Metadata.ContentModifiedAtUtc = overview.CalculatedAtUtc;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text[HeadingKey(overview)].Value, null),
        ];
        var entries = overview.Games
            .SelectMany(game => (HasWall(game) ? game.WallItems : game.Gainers.Concat(game.Losers)).Select(item => new ItemListEntry(NameOf(item), PathOf(game, item))))
            .ToList();
        foreach (var node in itemListNodeBuilder.Build(Metadata, text[HeadingKey(overview)].Value, entries.Count, entries))
        {
            Metadata.StructuredData.Add(node);
        }
    }
}
