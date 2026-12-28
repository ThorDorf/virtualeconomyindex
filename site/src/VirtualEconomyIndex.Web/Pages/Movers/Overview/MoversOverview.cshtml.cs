using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.ShareCards;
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
/// <c>/movers/</c>, "What moved today": per released game the rise and the fall with the most money in them, and a few more, of the last 24 hours, or of the last 7 or 30
/// days in a game that was quiet (product specification section 3.9; address: owner decision of 2026-12-22). The rows are those of the stored lists of the games.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class MoversOverviewModel(
    IMoversOverviewQuery overviewQuery,
    IPageIndexStateResolver indexStateResolver,
    IPagePatternBuilder pagePatternBuilder,
    IItemListNodeBuilder itemListNodeBuilder,
    IDisplayFormatter displayFormatter,
    GameFaces gameFaces,
    IItemImageUrlProvider imageUrls,
    IOptions<MoversListOptions> options,
    IStringLocalizer<MoversOverviewModel> text) : PublicPageModel
{
    public const string PagePath = "/movers/";

    private const string NameBar = " | ";

    /// <summary>A game with fewer moves than this is left out.</summary>
    private const int FewestTiles = 2;

    /// <summary>The items of each direction that a phone shows.</summary>
    private const int TilesPerDirectionOnPhone = 2;

    private const string MixedWindows = "Mixed";

    public string Heading { get; private set; } = string.Empty;

    public IReadOnlyList<MoversOverviewGame> Games { get; private set; } = [];

    /// <summary>The first rise with a picture, for the stage; null without one.</summary>
    public MoversOverviewTile? Lead { get; private set; }

    /// <summary>The light of the game of <see cref="Lead"/>.</summary>
    public int LightHue { get; private set; } = GameFace.NeutralLightHue;

    /// <summary>The games as icons, each leading to its part of the page.</summary>
    public IReadOnlyList<GamesMenuGame> GameIcons { get; private set; } = [];

    public string MethodologyPath => options.Value.MethodologyPath;

    public IStringLocalizer<MoversOverviewModel> Text => text;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var overview = await overviewQuery.GetAsync(options.Value.OverviewItemsPerDirection, options.Value.OverviewWallItemCount, cancellationToken);
        var games = new List<MoversOverviewGame>();
        foreach (var game in overview.Games.Where(game => game.WallItems.Count >= FewestTiles))
        {
            games.Add(new MoversOverviewGame(
                game.Slug,
                game.Name,
                text["Window." + game.WindowKey].Value,
                [.. ShownItemsOf(game).GroupBy(item => item.ChangePercent > 0m).SelectMany(direction => direction.Select((item, index) => TileOf(game, item, index >= TilesPerDirectionOnPhone)))],
                await LinksOfAsync(game, cancellationToken)));
        }

        Games = games;
        var faces = await gameFaces.GetAsync(cancellationToken);
        GameIcons = [.. games.Select(game => IconOf(game, faces.GetValueOrDefault(game.Slug) ?? GameFace.None))];
        if (games.Find(game => game.Tiles.Any(IsForStage)) is { } leading)
        {
            Lead = leading.Tiles.First(IsForStage);
            LightHue = (faces.GetValueOrDefault(leading.Slug) ?? GameFace.None).LightHue;
        }

        Heading = text[HeadingKey(overview)].Value;
        Metadata.OpenGraph.Card = new PageShareCard(
            Heading,
            overview.Games
                .Select(game => ShownItemsOf(game).Where(item => imageUrls.HasPicture(item.ImageSourceUrl)).MaxBy(item => Math.Abs(item.ChangePercent)))
                .OfType<MoversOverviewItemReadModel>()
                .OrderByDescending(item => Math.Abs(item.ChangePercent))
                .Select(item => ShareCardTiles.Moved(item.ImageSourceUrl, item.ChangePercent)));
        FillMetadata(overview);
    }

    private static string PathOf(MoversOverviewGameReadModel game, MoversOverviewItemReadModel item) =>
        item.ContainerPagePath ?? ItemPageBodyBuilder.ItemPath(game.Slug, item.ItemSlug);

    private static bool IsForStage(MoversOverviewTile tile) => tile.HasRisen && tile.ImageKey is not null;

    private static GamesMenuGame IconOf(MoversOverviewGame game, GameFace face)
    {
        var target = "#" + game.SectionIdentifier;
        return new GamesMenuGame(game.Slug, game.Name, target, face.ImageKey, face.Tint, face.FillsTile, face.LightHue);
    }

    /// <summary>The rises, then the falls, as many of each as there are; in both those with a picture first, then by money.</summary>
    private List<MoversOverviewItemReadModel> ShownItemsOf(MoversOverviewGameReadModel game)
    {
        var count = options.Value.OverviewItemsPerGame;
        var items = game.WallItems.OrderBy(item => !imageUrls.HasPicture(item.ImageSourceUrl)).ToLookup(item => item.ChangePercent > 0m);
        var falls = items[false].Take(Math.Max(count / 2, count - items[true].Count())).ToList();
        return [.. items[true].Take(count - falls.Count), .. falls];
    }

    private MoversOverviewTile TileOf(MoversOverviewGameReadModel game, MoversOverviewItemReadModel item, bool isFurther)
    {
        var name = item.ItemName.TrimStart('★', ' ');
        var bar = name.IndexOf(NameBar, StringComparison.Ordinal);
        var kind = string.Join(", ", new[] { bar > 0 ? name[..bar] : null, VariantLabels.Shown(item.VariantLabel) }.OfType<string>());
        var hasPicture = imageUrls.HasPicture(item.ImageSourceUrl);
        return new MoversOverviewTile(
            kind.Length == 0 ? null : kind,
            bar > 0 ? name[(bar + NameBar.Length)..].Replace(NameBar, ", ", StringComparison.Ordinal) : name,
            ItemPageBodyBuilder.VersionPath(PathOf(game, item), item.VariantLabel, item.VariantSlug, game.WindowKey),
            hasPicture ? item.ImageSourceUrl : null,
            item.ChangePercent > 0m,
            displayFormatter.FormatChangePercent(item.ChangePercent),
            displayFormatter.FormatShortPrice(item.Price, game.NativeCurrencyCode),
            isFurther);
    }

    /// <summary>The window of the page: that of its games, or <see cref="MixedWindows"/> when they differ, so that "today" is never untrue.</summary>
    private static string WindowOf(MoversOverviewReadModel overview) =>
        overview.Games.Select(game => game.WindowKey).Distinct(StringComparer.Ordinal).Take(2).ToList() is [var only] ? only : MixedWindows;

    private static string HeadingKey(MoversOverviewReadModel overview) => "Heading." + WindowOf(overview);

    private string NameOf(MoversOverviewItemReadModel item) =>
        VariantLabels.Shown(item.VariantLabel) is { } label ? text["ItemWithVariant", item.ItemName, label].Value : item.ItemName;

    private async Task<List<MoversOverviewLink>> LinksOfAsync(MoversOverviewGameReadModel game, CancellationToken cancellationToken)
    {
        var links = new List<MoversOverviewLink>();
        await AddIfServedAsync(text["AllGainers"].Value, MoversPaths.Gainers(game.Slug), game.WindowKey);
        await AddIfServedAsync(text["AllLosers"].Value, MoversPaths.Losers(game.Slug), game.WindowKey);
        return links;

        async Task AddIfServedAsync(string linkText, string path, string windowKey)
        {
            if (await indexStateResolver.ResolveAsync(path, cancellationToken) != IndexState.Hidden)
            {
                links.Add(new MoversOverviewLink(linkText, windowKey == MoversWindowKeys.Hours24 ? path : $"{path}?{MoversPageModelBase.WindowParameter}={windowKey}"));
            }
        }
    }

    private void FillMetadata(MoversOverviewReadModel overview)
    {
        this.SetPageType(WebPageTypes.Movers);
        Metadata.CacheTags.Add(CacheTags.PricesAll);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle." + WindowOf(overview)].Value);
        Metadata.Description = text["PageDescription"].Value;
        Metadata.CanonicalPath = PagePath;
        Metadata.IndexState = Games.Count > 0 ? IndexState.Indexable : IndexState.NoIndex;
        Metadata.ContentModifiedAtUtc = overview.CalculatedAtUtc;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text[HeadingKey(overview)].Value, null),
        ];
        var entries = overview.Games
            .Where(game => game.WallItems.Count >= FewestTiles)
            .SelectMany(game => ShownItemsOf(game).Select(item => new ItemListEntry(NameOf(item), PathOf(game, item))))
            .ToList();
        foreach (var node in itemListNodeBuilder.Build(Metadata, text[HeadingKey(overview)].Value, entries.Count, entries))
        {
            Metadata.StructuredData.Add(node);
        }
    }
}
