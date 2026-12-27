using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ArticleLayout;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Features.Content.Markdown;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Discovery;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.LinkModules;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Article;

namespace VirtualEconomyIndex.Web.Pages.Learn.Articles;

/// <summary>
/// <c>/learn/{articleSlug}/</c>: one article or guide of <c>content/articles/</c> in <c>_ArticleLayout</c> (task WEB-041,
/// specification section 3.17). A draft or unknown article is a 404.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class ArticleModel(
    IContentDocumentService contentDocumentService,
    IPagePatternBuilder pagePatternBuilder,
    IArticleNodeBuilder articleNodeBuilder,
    ILinkModuleBuilder linkModuleBuilder,
    ToolCatalogue toolCatalogue,
    IEditorialShowcaseBuilder showcaseBuilder,
    IGameListQuery gameListQuery,
    IStringLocalizerFactory localizerFactory,
    IOptions<LearnOptions> options,
    IStringLocalizer<ArticleModel> text) : EditorialPageModel(contentDocumentService, pagePatternBuilder)
{
    private const string LinkModulePageType = "Article";
    private const string RelatedArticlesModuleName = "RelatedArticles";

    /// <summary>The shared author name is no person, so the structured data names the publisher as the author instead.</summary>
    private const string EditorialTeamSlug = "editorial-team";

    private readonly IContentDocumentService contentDocuments = contentDocumentService;

    /// <summary>The body with its two <c>InContent</c> advertising slots.</summary>
    public ContentBodyViewModel BodyView { get; private set; } = null!;

    /// <summary>The reading time as printed in the byline, for example "4 minute read".</summary>
    public string ReadingTimeText { get; private set; } = string.Empty;

    /// <summary>The name of the person who reviewed a machine-assisted text; <c>null</c> until a review is recorded.</summary>
    public string? ReviewerName { get; private set; }

    /// <summary>The date of the review; set together with <see cref="ReviewerName"/>.</summary>
    public DateTimeOffset? ReviewedOn { get; private set; }

    /// <summary>Whether the disclosure sentence is printed above the body.</summary>
    public bool ShowsAffiliateDisclosure { get; private set; }

    /// <summary>The items the article is about, as cards below the text.</summary>
    public IReadOnlyList<ItemGridEntry> Items { get; private set; } = [];

    /// <summary>The articles to read next.</summary>
    public IReadOnlyList<EditorialTile> NextArticles { get; private set; } = [];

    /// <summary>The data of the layout, also stored in the view data under <see cref="ArticleLayoutModel.ViewDataKey"/>.</summary>
    public ArticleLayoutModel LayoutData { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(string articleSlug, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(articleSlug);

        if (options.Value.MovedArticles.TryGetValue(articleSlug, out var newPath))
        {
            return RedirectPermanent(newPath);
        }

        var notFound = await LoadDocumentAsync(LearnPaths.Article(articleSlug), cancellationToken);
        if (notFound is not null)
        {
            return notFound;
        }

        this.SetPageType(WebPageTypes.Article);
        var frontMatter = Document.FrontMatter;
        var publishedOn = ToInstant(frontMatter.Published) ?? new DateTimeOffset(Document.ModifiedAtUtc, TimeSpan.Zero);
        var updatedOn = ToInstant(frontMatter.Updated);

        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["BreadcrumbLearn"].Value, LearnPaths.Hub),
            new BreadcrumbEntry(frontMatter.Title, null),
        ];

        var author = await ReadAuthorAsync(frontMatter.Author, cancellationToken);
        await ReadReviewAsync(frontMatter, cancellationToken);
        BodyView = new ContentBodyViewModel(Document.Body, ContentBodyViewModel.MaximumInContentSlotCount);
        ReadingTimeText = text["ReadingTime", ReadingTime.Minutes(Document.Body.WordCount)].Value;
        ShowsAffiliateDisclosure = frontMatter.Disclosure == ContentDisclosure.Affiliate;

        var opensByItself = Document.Body.Segments.OfType<PartialContentSegment>().FirstOrDefault() is { Model: IArticleOpening } opening
            && ReferenceEquals(Document.Body.Segments[0], opening);
        Items = opensByItself ? [] : await showcaseBuilder.BuildItemsAsync(Document, cancellationToken);
        NextArticles = await showcaseBuilder.BuildTilesAsync(await FindNextPathsAsync(frontMatter, cancellationToken), cancellationToken);
        IReadOnlyList<BreadcrumbItem> trail = [.. Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path))];
        var showcase = await showcaseBuilder.BuildAsync(Document, cancellationToken);
        LayoutData = new ArticleLayoutModel(
            frontMatter.Title,
            trail,
            author?.Title ?? text["PublisherName"].Value,
            frontMatter.Author ?? string.Empty,
            AuthorPortraitUrl: null,
            publishedOn,
            updatedOn > publishedOn ? updatedOn : null,
            Document.Body.WordCount < options.Value.ContentsMinimumWords ? [] : [.. Document.Body.Headings.Select(heading => new ArticleHeading(heading.Text, heading.Identifier))],
            [.. frontMatter.Sources.Select(source => new ArticleLink(source.Title, source.Url))],
            BuildRelated(frontMatter),
            opensByItself ? null : showcase.ToStage(frontMatter.Title, frontMatter.Description, trail))
        {
            OpensWithText = opensByItself,
        };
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
        Metadata.OpenGraph.Card = new PageShareCard(
            frontMatter.Title,
            Items.Select(item => new PageShareCardTile(item.ImageKey)).Prepend(new PageShareCardTile(showcase.ImageKey)));
        return Page();
    }

    private static DateTimeOffset? ToInstant(DateOnly? date) =>
        date is { } value ? new DateTimeOffset(value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) : null;

    private async Task<ContentFrontMatter?> ReadAuthorAsync(string? authorSlug, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(authorSlug))
        {
            return null;
        }

        var document = await contentDocuments.GetOutlineAsync(LearnPaths.Author(authorSlug), cancellationToken);
        return document?.FrontMatter;
    }

    /// <summary>A machine-assisted text names its reviewer once a review is recorded; without one the byline claims none.</summary>
    private async Task ReadReviewAsync(ContentFrontMatter frontMatter, CancellationToken cancellationToken)
    {
        if (!frontMatter.MachineAssisted || frontMatter.Reviewed is null)
        {
            return;
        }

        var reviewer = await ReadAuthorAsync(frontMatter.Reviewer, cancellationToken);
        if (reviewer is not null)
        {
            ReviewerName = reviewer.Title;
            ReviewedOn = ToInstant(frontMatter.Reviewed);
        }
    }

    /// <summary>The newest other articles about the same game, then those about every game; never another game.</summary>
    private async Task<IReadOnlyList<string>> FindNextPathsAsync(ContentFrontMatter frontMatter, CancellationToken cancellationToken)
    {
        var gameSlug = frontMatter.Game?.ToGameSlug();
        var games = await gameListQuery.GetAsync(cancellationToken);
        var candidates = (await ArticleList.ReadAllAsync(contentDocuments, cancellationToken))
            .Where(article => options.Value.IsListed(article.UrlPath))
            .Where(article => GameGroups.IsOpen(article.GameSlug, games))
            .Where(article => article.GameSlug is null || gameSlug is null || article.GameSlug == gameSlug)
            .OrderByDescending(article => article.GameSlug == gameSlug)
            .Select(article => new LinkCandidate(article.Title, article.UrlPath, IndexState.Indexable));
        var module = linkModuleBuilder.Build(LinkModulePageType, RelatedArticlesModuleName, Metadata.CanonicalPath, candidates);
        return module is null ? [] : [.. module.Entries.Select(entry => entry.Path)];
    }

    /// <summary>The first registered tool of <c>related-tools</c>.</summary>
    private IReadOnlyList<ArticleLink> BuildRelated(ContentFrontMatter frontMatter)
    {
        var tool = frontMatter.Game?.ToGameSlug() is not { } gameSlug
            ? null
            : frontMatter.RelatedTools.Select(toolSlug => toolCatalogue.Find(gameSlug, toolSlug)).FirstOrDefault(descriptor => descriptor is not null);
        return tool is null
            ? []
            : [new ArticleLink(localizerFactory.Create(tool.ResourceType)[tool.TitleResourceKey].Value, ToolsDiscoveryPaths.ToolPagePath(tool))];
    }
}
