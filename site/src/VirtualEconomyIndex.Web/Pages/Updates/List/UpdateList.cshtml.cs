using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

namespace VirtualEconomyIndex.Web.Pages.Updates.List;

/// <summary>
/// <c>/{game}/updates/</c>: every published update page of a game, newest first (task WEB-033). An update that was only detected
/// has no page and is not listed. While a game has no update page the list answers 200 but asks search engines not to index it.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class UpdateListModel(
    IGameUpdateListQuery gameUpdateListQuery,
    UpdateTiles updateTiles,
    IContentDocumentService contentDocumentService,
    IEditorialShowcaseBuilder showcaseBuilder,
    IPagePatternBuilder pagePatternBuilder,
    IItemListNodeBuilder itemListNodeBuilder,
    IOptions<UpdatesListOptions> options,
    IStringLocalizer<UpdateListModel> text) : PublicPageModel
{
    public string GameSlug { get; private set; } = string.Empty;

    public string GameName { get; private set; } = string.Empty;

    /// <summary>The opening of the page, with the item or the line of the newest update.</summary>
    public StageContent Stage { get; private set; } = null!;

    public IReadOnlyList<EditorialTile> Updates { get; private set; } = [];

    /// <summary>Announced events; they have no page yet, so they are text without a link.</summary>
    public IReadOnlyList<GameUpdateListEntryReadModel> Upcoming { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        // Tagged before the 404, so that a cached one is evicted with the rest when the content import publishes a page.
        Metadata.CacheTags.Add(CacheTags.Content);
        if (await gameUpdateListQuery.GetAsync(gameSlug, options.Value.MaximumEntries, cancellationToken) is not { } read)
        {
            return NotFound();
        }

        GameSlug = read.Game.Slug;
        GameName = read.Game.Name;
        Upcoming = read.Upcoming;
        var updates = (await updateTiles.ReadAsync(GameSlug, cancellationToken)).Take(options.Value.MaximumEntries).ToList();
        Updates = await updateTiles.BuildAsync(updates, cancellationToken);

        var heading = text["Heading", GameName].Value;
        this.SetPageType(WebPageTypes.EditorialHub);
        this.SetGame(GameSlug, read.Game.Identifier);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text.ForGame("Title", read.Game.ShortName, read.Game.ShortName));
        Metadata.Description = text.ForGame("Description", read.Game.ShortName, GameName);
        Metadata.CanonicalPath = UpdatePaths.List(GameSlug);
        Metadata.IndexState = Updates.Count > 0 ? IndexState.Indexable : IndexState.NoIndex;
        Metadata.ContentModifiedAtUtc = updates.Count > 0 ? updates.Max(update => update.UpdatedOn).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) : null;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(GameName, GameHubPaths.Hub(GameSlug)),
            new BreadcrumbEntry(text["BreadcrumbUpdates"].Value, null),
        ];
        var entries = updates.Select(update => new ItemListEntry(update.Title, update.UrlPath)).ToList();
        foreach (var node in itemListNodeBuilder.Build(Metadata, heading, entries.Count, entries))
        {
            Metadata.StructuredData.Add(node);
        }

        Stage = await BuildStageAsync(heading, cancellationToken);
        Metadata.OpenGraph.Card = new PageShareCard(heading, Updates.Select(update => new PageShareCardTile(update.Content.ImageKey)));
        return Page();
    }

    private async Task<StageContent> BuildStageAsync(string heading, CancellationToken cancellationToken)
    {
        IReadOnlyList<BreadcrumbItem> trail = [.. Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path))];
        var newest = Updates.Count > 0 && Updates[0].Content.Url is { } newestPath ? await contentDocumentService.GetByUrlPathAsync(newestPath, cancellationToken) : null;
        var showcase = newest is null ? EditorialShowcase.Empty : await showcaseBuilder.BuildAsync(newest, cancellationToken);
        var stage = showcase.ToStage(heading, text["Introduction"].Value, trail);
        return newest is null
            ? stage
            : stage with { ActionText = text["NewestAction"].Value, ActionUrl = newest.UrlPath };
    }
}
