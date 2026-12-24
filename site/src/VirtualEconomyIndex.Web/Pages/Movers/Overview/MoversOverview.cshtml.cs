using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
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
    IItemPictureColour pictureColour,
    IItemImageUrlProvider imageUrls,
    IOptions<MoversListOptions> options,
    IStringLocalizer<MoversOverviewModel> text) : PublicPageModel
{
    public const string PagePath = "/movers/";

    private const string NameBar = " | ";

    /// <summary>The items of a game that stand large.</summary>
    public const int LargeTileCount = 2;

    private const string MixedWindows = "Mixed";

    public string Heading { get; private set; } = string.Empty;

    public IReadOnlyList<MoversOverviewGame> Games { get; private set; } = [];

    public string MethodologyPath => options.Value.MethodologyPath;

    public IStringLocalizer<MoversOverviewModel> Text => text;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var overview = await overviewQuery.GetAsync(options.Value.OverviewItemsPerDirection, options.Value.OverviewWallItemCount, cancellationToken);
        var games = new List<MoversOverviewGame>();
        foreach (var game in overview.Games.Where(game => game.WallItems.Count >= LargeTileCount))
        {
            games.Add(new MoversOverviewGame(
                game.Slug,
                game.Name,
                text["Window." + game.WindowKey].Value,
                [.. ShownItemsOf(game).Select(item => TileOf(game, item))],
                await LinksOfAsync(game, cancellationToken)));
        }

        Games = games;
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

    /// <summary>First the rise and the fall with the most money in them, those with a picture before the others; then the rest by money.</summary>
    private List<MoversOverviewItemReadModel> ShownItemsOf(MoversOverviewGameReadModel game)
    {
        var items = game.WallItems.OrderBy(item => !imageUrls.HasPicture(item.ImageSourceUrl)).ToList();
        var large = new[] { items.Find(item => item.ChangePercent > 0m), items.Find(item => item.ChangePercent < 0m) }.OfType<MoversOverviewItemReadModel>().ToList();
        return [.. large.Concat(items.Except(large)).Take(options.Value.OverviewItemsPerGame)];
    }

    private MoversOverviewTile TileOf(MoversOverviewGameReadModel game, MoversOverviewItemReadModel item)
    {
        var name = item.ItemName.TrimStart('★', ' ');
        var bar = name.IndexOf(NameBar, StringComparison.Ordinal);
        var kind = string.Join(", ", new[] { bar > 0 ? name[..bar] : null, VariantLabels.Shown(item.VariantLabel) }.OfType<string>());
        var hasPicture = imageUrls.HasPicture(item.ImageSourceUrl);
        return new MoversOverviewTile(
            kind.Length == 0 ? null : kind,
            bar > 0 ? name[(bar + NameBar.Length)..].Replace(NameBar, ", ", StringComparison.Ordinal) : name,
            PathOf(game, item),
            hasPicture ? item.ImageSourceUrl : null,
            ItemTintColour.AttributeValue(hasPicture ? pictureColour.GetHueStep(item.ImageSourceUrl) : ItemTintColour.OfName(name)),
            item.ChangePercent > 0m,
            displayFormatter.FormatChangePercent(item.ChangePercent),
            displayFormatter.FormatShortPrice(item.Price, game.NativeCurrencyCode));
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
            .Where(game => game.WallItems.Count >= LargeTileCount)
            .SelectMany(game => ShownItemsOf(game).Select(item => new ItemListEntry(NameOf(item), PathOf(game, item))))
            .ToList();
        foreach (var node in itemListNodeBuilder.Build(Metadata, text[HeadingKey(overview)].Value, entries.Count, entries))
        {
            Metadata.StructuredData.Add(node);
        }
    }
}
