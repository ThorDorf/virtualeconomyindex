using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Discovery;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Pages.Tools.Hub;

/// <summary>
/// <c>/{gameSlug}/tools/</c>: lists every registered tool of the game (task TLS-005). The list comes from
/// <see cref="ToolCatalogue"/>, so a new tool appears here without an edit to this page. A game with one tool has no list: its address leads to that tool.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class ToolsHubModel(ToolPageContext context, AnsweredToolCards answeredCards, IStringLocalizer<ToolsHubModel> text) : PublicPageModel
{
    [BindProperty(SupportsGet = true)]
    public string GameSlug { get; set; } = string.Empty;

    public IReadOnlyList<ToolCard> Cards { get; private set; } = [];

    /// <summary>The breadcrumb as the visible trail component prints it; the same entries feed structured data.</summary>
    public IReadOnlyList<BreadcrumbItem> Trail { get; private set; } = [];

    /// <summary>The opening of the page.</summary>
    public StageContent Stage { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var descriptors = context.Catalogue.GetTools(GameSlug);
        if (descriptors.Count == 0)
        {
            return NotFound();
        }

        var games = await context.GameListQuery.GetAsync(cancellationToken);
        var game = games.Games.FirstOrDefault(entry => string.Equals(entry.Slug, GameSlug, StringComparison.Ordinal));
        if (game is null)
        {
            return NotFound();
        }

        // A page to choose from one tool is an empty step, so the visitor goes straight to the tool.
        if (descriptors.Count == 1)
        {
            return Redirect(ToolsDiscoveryPaths.ToolPagePath(descriptors[0]));
        }

        this.SetGame(GameSlug, game.GameIdentifier);

        Cards = await answeredCards.GetAsync(GameSlug, cancellationToken);
        Metadata.CacheTags.Add(CacheTags.Prices(game.GameIdentifier));

        Metadata.Title = text.ForGame("Title", GameSlug, game.Name);
        Metadata.Description = text.ForGame("Description", GameSlug, game.Name);
        Metadata.CanonicalPath = $"/{GameSlug}/tools/";
        Metadata.IndexState = IndexState.Indexable;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(context.SharedLocalizer["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(game.Name, $"/{GameSlug}/"),
            new BreadcrumbEntry(context.SharedLocalizer["BreadcrumbTools"].Value, null),
        ];
        var updated = descriptors.Max(descriptor => descriptor.LastModifiedOn).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        Metadata.ContentModifiedAtUtc = updated;
        Trail = Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList();
        Metadata.StructuredData.Add(context.WebPageNodeBuilder.Build(Metadata, description: Metadata.Description));
        ViewData[LayoutViewDataKeys.Title] = Metadata.Title;

        Stage = new StageContent(
            text.ForGame("Heading", GameSlug, game.Name),
            Lead: text["Purpose"].Value,
            Tint: Cards.FirstOrDefault(card => card.Tint is not null)?.Tint,
            Trail: Trail);
        Metadata.OpenGraph.Card = new PageShareCard(Stage.Name, Cards.Select(card => new PageShareCardTile(card.ImageKey)));
        return Page();
    }
}
