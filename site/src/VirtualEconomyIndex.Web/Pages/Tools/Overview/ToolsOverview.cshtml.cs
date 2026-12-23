using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Pages.Tools.Discovery;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Pages.Tools.Overview;

/// <summary>
/// <c>/tools/</c>: the tools of every released game in one place. A tool that several games have stands once, with the games as
/// pictures; the others stand below the name of their game.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class ToolsOverviewModel(
    ToolPageContext context,
    AnsweredToolCards answeredCards,
    GameFaces gameFaces,
    IStringLocalizer<ToolsOverviewModel> text) : PublicPageModel
{
    /// <summary>The colour of the stage: that of the drawing beside the tools on other pages.</summary>
    private const int StageTint = 7;

    public StageContent Stage { get; private set; } = null!;

    public IReadOnlyList<ToolOfEveryGame> InEveryGame { get; private set; } = [];

    public IReadOnlyList<ToolsOfOneGame> OfOneGame { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var games = (await context.GameListQuery.GetAsync(cancellationToken)).Games;
        var tools = games.SelectMany(game => context.Catalogue.GetTools(game.Slug)).ToList();
        if (tools.Count == 0)
        {
            return NotFound();
        }

        var faces = await gameFaces.GetAsync(cancellationToken);
        InEveryGame =
        [
            .. tools.GroupBy(tool => tool.ToolSlug, StringComparer.Ordinal).Where(group => group.Count() > 1).Select(group => new ToolOfEveryGame(
                group.Key,
                context.LocalizerFactory.Create(group.First().ResourceType)[group.First().TitleResourceKey].Value,
                [.. group.Select(tool => LinkOf(games.First(game => game.Slug == tool.GameSlug), ToolsDiscoveryPaths.ToolPagePath(tool), faces))])),
        ];
        OfOneGame = await ReadToolsOfOneGameAsync(games, cancellationToken);

        Metadata.CacheTags.Add(CacheTags.PricesAll);
        Metadata.Title = text["Title"].Value;
        Metadata.Description = text["Description"].Value;
        Metadata.CanonicalPath = ToolsDiscoveryPaths.OverviewPath;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.Breadcrumb = [new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"), new BreadcrumbEntry(text["Heading"].Value, null)];
        Metadata.ContentModifiedAtUtc = tools.Max(tool => tool.LastModifiedOn).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        Metadata.StructuredData.Add(context.WebPageNodeBuilder.Build(Metadata, description: Metadata.Description));
        ViewData[LayoutViewDataKeys.Title] = Metadata.Title;

        Stage = new StageContent(
            text["Heading"].Value,
            Lead: text["Purpose"].Value,
            Tint: StageTint,
            Trail: [.. Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path))]);
        return Page();
    }

    private async Task<IReadOnlyList<ToolsOfOneGame>> ReadToolsOfOneGameAsync(IReadOnlyList<GameListEntryReadModel> games, CancellationToken cancellationToken)
    {
        var sharedPaths = InEveryGame.SelectMany(tool => tool.Games).Select(game => game.Path).ToHashSet(StringComparer.Ordinal);
        var groups = new List<ToolsOfOneGame>();
        var single = new List<ToolCard>();
        foreach (var game in games)
        {
            var cards = (await answeredCards.GetAsync(game.Slug, cancellationToken)).Where(card => !sharedPaths.Contains(card.Url)).ToList();
            if (cards is [var only])
            {
                single.Add(only with { Title = text["TitleWithGame", game.Name, only.Title].Value });
            }
            else if (cards.Count > 0)
            {
                groups.Add(new ToolsOfOneGame(game.Slug, game.Name, cards));
            }
        }

        if (single.Count > 0)
        {
            groups.Add(new ToolsOfOneGame("more-games", text["MoreHeading"].Value, single));
        }

        return groups;
    }

    private GamesMenuGame LinkOf(GameListEntryReadModel game, string path, IReadOnlyDictionary<string, GameFace> faces)
    {
        var face = faces.GetValueOrDefault(game.Slug);
        return new GamesMenuGame(game.Name, path, face?.ImageKey, face?.Tint ?? gameFaces.TintWithoutPicture(game.Slug));
    }
}
