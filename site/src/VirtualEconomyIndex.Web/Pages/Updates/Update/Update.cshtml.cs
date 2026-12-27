using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ArticleLayout;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Learn.Articles;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Updates.List;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Article;

namespace VirtualEconomyIndex.Web.Pages.Updates.Update;

/// <summary>
/// <c>/{game}/updates/{updateSlug}/</c>: what an update added, what it changed and what the market did since, around a written text
/// (task WEB-034, specification section 3.10). A draft or unknown text is a 404. A text whose update the monitor has not recorded
/// (one older than the feed, or published before the catalogue has the new items) shows without the market parts; the content
/// import links it as soon as the update is there. The cache tags of the prices keep the page fresh.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class UpdateModel(
    IUpdatePageQuery updatePageQuery,
    IGameUpdateListQuery gameUpdateListQuery,
    IContentDocumentService contentDocumentService,
    IPagePatternBuilder pagePatternBuilder,
    IArticleNodeBuilder articleNodeBuilder,
    IEditorialShowcaseBuilder showcaseBuilder,
    UpdateTiles updateTiles,
    IDisplayFormatter formatter,
    IStringLocalizer<UpdateModel> text) : EditorialPageModel(contentDocumentService, pagePatternBuilder)
{
    /// <summary>The identifier the item grid gives its heading.</summary>
    public const string NewItemsHeadingIdentifier = "item-grid-new-items";
    public const string ReleaseHeadingIdentifier = "the-release";
    public const string MarketHeadingIdentifier = "market-since";

    /// <summary>Fills whole rows of two and of three cards.</summary>
    private const int MoversPerDirection = 6;

    private const int InContentSlotCount = 1;

    /// <summary>The shared author name is no person, so the structured data names the publisher as the author instead.</summary>
    private const string EditorialTeamSlug = "editorial-team";

    private readonly IContentDocumentService contentDocuments = contentDocumentService;
    private readonly IPagePatternBuilder patterns = pagePatternBuilder;

    public ContentBodyViewModel BodyView { get; private set; } = null!;

    public bool ShowsAffiliateDisclosure { get; private set; }

    /// <summary>The released items with their first and current price; empty when the update released none.</summary>
    public IReadOnlyList<ItemGridEntry> NewItems { get; private set; } = [];

    /// <summary>The released cases and collections whose page is served.</summary>
    public IReadOnlyList<ArticleLink> ReleaseLinks { get; private set; } = [];

    public IndexEffectText? IndexEffect { get; private set; }

    /// <summary>The items whose price rose most since the update.</summary>
    public IReadOnlyList<ItemGridEntry> Gainers { get; private set; } = [];

    /// <summary>The items whose price fell most since the update.</summary>
    public IReadOnlyList<ItemGridEntry> Losers { get; private set; } = [];

    public bool HasMarketEffect => IndexEffect is not null || Gainers.Count > 0 || Losers.Count > 0;

    /// <summary>The next newer and the next older update.</summary>
    public IReadOnlyList<EditorialTile> NextUpdates { get; private set; } = [];

    public ArticleLayoutModel LayoutData { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(string gameSlug, string updateSlug, CancellationToken cancellationToken)
    {
        var path = UpdatePaths.Update(gameSlug, updateSlug);
        if (await LoadDocumentAsync(path, cancellationToken) is { } notFound)
        {
            return notFound;
        }

        if (await gameUpdateListQuery.GetAsync(gameSlug, 1, cancellationToken) is not { } list)
        {
            return NotFound();
        }

        this.SetPageType(WebPageTypes.Release);
        this.SetGame(list.Game.Slug, list.Game.Identifier);
        var frontMatter = Document.FrontMatter;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(list.Game.Name, GameHubPaths.Hub(gameSlug)),
            new BreadcrumbEntry(text["BreadcrumbUpdates"].Value, UpdatePaths.List(gameSlug)),
            new BreadcrumbEntry(frontMatter.Title, null),
        ];

        BodyView = new ContentBodyViewModel(Document.Body, InContentSlotCount);
        ShowsAffiliateDisclosure = frontMatter.Disclosure == ContentDisclosure.Affiliate;
        if (await updatePageQuery.GetAsync(gameSlug, updateSlug, cancellationToken) is { } read)
        {
            FillMarketParts(read);
        }

        await FindNextUpdatesAsync(gameSlug, cancellationToken);
        await FillLayoutAsync(gameSlug, list.Game.Name, cancellationToken);
        Metadata.OpenGraph.Card = new PageShareCard(Document.FrontMatter.Title, NewItems.Concat(Gainers).Concat(Losers).Select(item => new PageShareCardTile(item.ImageKey)));
        return Page();
    }

    private void FillMarketParts(UpdatePageReadModel read)
    {
        var items = read.Entities.Where(entity => entity.EntityType == GameUpdateEntityType.Item).ToList();
        if (items.Count > 0)
        {
            NewItems = BuildNewItems(items);
            Metadata.Title = patterns.BuildTitle(PagePatternType.Release, new Dictionary<string, string>(StringComparer.Ordinal) { ["release"] = Document.FrontMatter.Title });
        }

        ReleaseLinks =
        [
            .. read.Entities
                .Where(entity => entity.EntityType != GameUpdateEntityType.Item && entity.UrlPath is not null)
                .Select(entity => new ArticleLink(entity.Name, entity.UrlPath!)),
        ];
        if (read.IndexEffect is { } effect)
        {
            var key = effect.ChangePercent is null or 0m ? "IndexUnchanged" : "IndexMoved";
            IndexEffect = new IndexEffectText(
                text[key, effect.IndexName, formatter.FormatIndexValue(effect.ValueBefore), formatter.FormatIndexValue(effect.CurrentValue), formatter.FormatChangePercent(effect.ChangePercent)].Value,
                text["IndexLink", effect.IndexName].Value,
                IndexPageBodyBuilder.IndexPath(effect.IndexSlug));
        }

        Gainers = BuildMovers(read.GainersSinceUpdate);
        Losers = BuildMovers(read.LosersSinceUpdate);
    }

    private List<ItemGridEntry> BuildNewItems(IEnumerable<UpdatePageEntityReadModel> items) =>
    [
        .. items
            .OrderByDescending(item => item.CurrentReferencePrice?.Amount ?? 0m)
            .ThenBy(item => item.Name, StringComparer.Ordinal)
            .Select(item => new ItemGridEntry(
                item.Name,
                item.UrlPath,
                item.ImageSourceUrl,
                item.CurrentReferencePrice?.Amount ?? item.FirstObservedPrice,
                item.ChangeSinceFirstObservedPercent,
                text["SinceRelease"].Value,
                Note: item.CurrentReferencePrice is null && item.FirstObservedPrice is null ? text["PricePending"].Value : null)),
    ];

    private List<ItemGridEntry> BuildMovers(IEnumerable<UpdatePageMoverReadModel> movers) =>
    [
        .. movers.Take(MoversPerDirection).Select(mover => new ItemGridEntry(
            VariantLabels.Shown(mover.VariantLabel) is { } label ? text["ItemWithVariant", mover.ItemName, label].Value : mover.ItemName,
            mover.UrlPath is null ? null : ItemPageBodyBuilder.VersionPath(mover.UrlPath, mover.VariantLabel, mover.VariantSlug),
            mover.ImageSourceUrl,
            mover.CurrentReferencePrice.Amount,
            mover.ChangePercent,
            text["SinceUpdate"].Value)),
    ];

    private async Task FindNextUpdatesAsync(string gameSlug, CancellationToken cancellationToken)
    {
        var updates = (await updateTiles.ReadAsync(gameSlug, cancellationToken)).ToList();
        var position = updates.FindIndex(update => string.Equals(update.UrlPath, Metadata.CanonicalPath, StringComparison.Ordinal));
        var neighbours = updates.Where((_, index) => position >= 0 && Math.Abs(index - position) == 1).ToList();
        NextUpdates = await updateTiles.BuildAsync(neighbours, cancellationToken);
    }

    private async Task FillLayoutAsync(string gameSlug, string gameName, CancellationToken cancellationToken)
    {
        var frontMatter = Document.FrontMatter;
        var author = string.IsNullOrEmpty(frontMatter.Author)
            ? null
            : (await contentDocuments.GetOutlineAsync(LearnPaths.Author(frontMatter.Author), cancellationToken))?.FrontMatter;
        var publishedOn = ToInstant(frontMatter.Published) ?? new DateTimeOffset(Document.ModifiedAtUtc, TimeSpan.Zero);
        var updatedOn = ToInstant(frontMatter.Updated);
        IReadOnlyList<BreadcrumbItem> trail = [.. Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path))];
        var showcase = await showcaseBuilder.BuildAsync(Document, cancellationToken);

        var headings = new List<ArticleHeading>();
        if (NewItems.Count > 0)
        {
            headings.Add(new ArticleHeading(text["NewItemsHeading"].Value, NewItemsHeadingIdentifier));
        }

        if (ReleaseLinks.Count > 0)
        {
            headings.Add(new ArticleHeading(text["ReleaseHeading"].Value, ReleaseHeadingIdentifier));
        }

        if (HasMarketEffect)
        {
            headings.Add(new ArticleHeading(text["MarketHeading"].Value, MarketHeadingIdentifier));
        }

        headings.AddRange(Document.Body.Headings.Select(heading => new ArticleHeading(heading.Text, heading.Identifier)));
        LayoutData = new ArticleLayoutModel(
            frontMatter.Title,
            trail,
            author?.Title ?? text["PublisherName"].Value,
            frontMatter.Author ?? string.Empty,
            AuthorPortraitUrl: null,
            publishedOn,
            updatedOn > publishedOn ? updatedOn : null,
            headings,
            [.. frontMatter.Sources.Select(source => new ArticleLink(source.Title, source.Url))],
            [
                new ArticleLink(text["AllUpdatesLink", gameName].Value, UpdatePaths.List(gameSlug)),
                new ArticleLink(text["GameLink", gameName].Value, GameHubPaths.Hub(gameSlug)),
            ],
            showcase.ToStage(frontMatter.Title, frontMatter.Description, trail));
        ViewData[ArticleLayoutModel.ViewDataKey] = LayoutData;

        var personAuthor = string.Equals(frontMatter.Author, EditorialTeamSlug, StringComparison.Ordinal) ? null : author;
        Metadata.StructuredData.Add(articleNodeBuilder.Build(new ArticleFacts(
            frontMatter.Title,
            frontMatter.Description,
            Metadata.CanonicalPath,
            [],
            publishedOn.UtcDateTime,
            Document.ModifiedAtUtc,
            personAuthor?.Title,
            personAuthor is null ? null : LayoutData.AuthorUrl)));
    }

    private static DateTimeOffset? ToInstant(DateOnly? date) =>
        date is { } value ? new DateTimeOffset(value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) : null;
}
