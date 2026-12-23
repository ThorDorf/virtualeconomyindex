using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Pages.Tools.Hub;

/// <summary>
/// <c>/{gameSlug}/tools/</c>: lists every registered tool of the game (task TLS-005). The list comes from
/// <see cref="ToolCatalogue"/>, so a new tool appears here without an edit to this page.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class ToolsHubModel(ToolPageContext context, IEnumerable<IToolHighlight> highlights, IItemPictureColour pictureColour, IStringLocalizer<ToolsHubModel> text) : PublicPageModel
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

        this.SetGame(GameSlug, game.GameIdentifier);

        Cards = await WithAnswersAsync(await context.Cards.GetAsync(GameSlug, exceptToolSlug: null, cancellationToken), cancellationToken);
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
        return Page();
    }

    /// <summary>Puts the current answer of every tool that has one on its card.</summary>
    private async Task<IReadOnlyList<ToolCard>> WithAnswersAsync(IReadOnlyList<ToolCard> cards, CancellationToken cancellationToken)
    {
        var answers = new Dictionary<string, ToolHighlight>(StringComparer.Ordinal);
        foreach (var highlight in highlights)
        {
            var path = $"/{GameSlug}/tools/{highlight.ToolSlug}/";
            if (cards.Any(card => card.Url == path) && await highlight.GetAsync(GameSlug, cancellationToken) is { } answer)
            {
                answers[path] = answer;
            }
        }

        return [.. cards.Select(card => answers.GetValueOrDefault(card.Url) switch
        {
            { ImageKey: { } picture } answer => card with { Highlight = answer, ImageKey = picture, Tint = pictureColour.GetHueStep(picture) },
            var answer => card with { Highlight = answer },
        })];
    }
}
