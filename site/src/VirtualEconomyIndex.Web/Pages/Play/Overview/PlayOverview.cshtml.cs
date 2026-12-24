using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Play.Overview;

/// <summary><c>/play/</c>: every game to play, each with its first question of today.</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class PlayOverviewModel(
    PlayTiles playTiles,
    HigherOrLowerGames higherOrLowerGames,
    GameFaces gameFaces,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IStringLocalizer<PlayOverviewModel> text) : PublicPageModel
{
    public const string PagePath = "/play/";

    public IStringLocalizer<PlayOverviewModel> Text => text;

    public IReadOnlyList<PlayTile> Tiles { get; private set; } = [];

    /// <summary>The games whose items "Higher or lower" can ask about, with their faces.</summary>
    public IReadOnlyList<PlayEconomy> Economies { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Tiles = await playTiles.GetAsync(cancellationToken);
        var faces = await gameFaces.GetAsync(cancellationToken);
        Economies = [.. (await higherOrLowerGames.GetPlayableAsync(cancellationToken)).Select(game => new PlayEconomy(game.Name, game.Path, faces.GetValueOrDefault(game.GameSlug, GameFace.None)))];

        this.SetPageType(HigherOrLowerModel.PageType);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle"].Value);
        Metadata.Description = text["PageDescription"].Value;
        Metadata.CanonicalPath = PagePath;
        Metadata.IndexState = Tiles.Count > 0 ? IndexState.Indexable : IndexState.NoIndex;
        Metadata.Breadcrumb = [new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"), new BreadcrumbEntry(text["Name"].Value, null)];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
    }
}
