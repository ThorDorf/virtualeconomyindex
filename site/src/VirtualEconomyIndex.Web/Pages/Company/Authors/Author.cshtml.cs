using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.GlossaryTermLayout;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.ProfilePage;

namespace VirtualEconomyIndex.Web.Pages.Company.Authors;

/// <summary>
/// <c>/authors/{authorSlug}/</c>: the page of one author, whose file is <c>content/authors/{authorSlug}.md</c>. A file of
/// another type under this path, or an unknown author, is not found. The page lists the published articles whose author is
/// this author, from the first page of the article list.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class AuthorModel : EditorialPageModel
{
    private readonly IContentDocumentService contentDocuments;
    private readonly IProfilePageNodeBuilder profilePageNodeBuilder;
    private readonly INavigationService navigationService;
    private readonly IGameListQuery gameListQuery;
    private readonly IEditorialShowcaseBuilder showcaseBuilder;
    private readonly IStringLocalizer<AuthorModel> text;

    public AuthorModel(
        IContentDocumentService contentDocumentService,
        IPagePatternBuilder pagePatternBuilder,
        IProfilePageNodeBuilder profilePageNodeBuilder,
        INavigationService navigationService,
        IGameListQuery gameListQuery,
        IEditorialShowcaseBuilder showcaseBuilder,
        IStringLocalizer<AuthorModel> text)
        : base(contentDocumentService, pagePatternBuilder)
    {
        ArgumentNullException.ThrowIfNull(profilePageNodeBuilder);
        ArgumentNullException.ThrowIfNull(navigationService);
        ArgumentNullException.ThrowIfNull(gameListQuery);
        ArgumentNullException.ThrowIfNull(showcaseBuilder);
        ArgumentNullException.ThrowIfNull(text);

        contentDocuments = contentDocumentService;
        this.profilePageNodeBuilder = profilePageNodeBuilder;
        this.navigationService = navigationService;
        this.gameListQuery = gameListQuery;
        this.showcaseBuilder = showcaseBuilder;
        this.text = text;
    }

    /// <summary>The URL path of the home page, the first crumb of every trail.</summary>
    public const string HomePath = "/";

    /// <summary>The URL path of the about page (decisions section 5), the second crumb of an author trail.</summary>
    public const string AboutPath = "/about/";

    private const string AuthorPathPrefix = "/authors/";
    private const string AuthorPathSuffix = "/";

    /// <summary>The first page of the article list, the only page this page reads.</summary>
    private const int ArticleListPageNumber = 1;

    /// <summary>The author's name: the front matter <c>title</c>, which is also the H1.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>The body of the author file, with no <c>InContent</c> slot (playbook 3.1 and convention W8).</summary>
    public ContentBodyViewModel BodyView { get; private set; } = null!;

    /// <summary>The breadcrumb trail as the breadcrumb component prints it.</summary>
    public IReadOnlyList<BreadcrumbItem> BreadcrumbTrail { get; private set; } = [];

    /// <summary>
    /// The published articles of this author on the first page of the article list, each with its picture and sorted by game;
    /// empty omits the section. An article about a game that is not open yet is left out.
    /// </summary>
    public IReadOnlyList<GlossaryLink> ArticleLinks { get; private set; } = [];

    /// <summary>The heading of the article section, "Articles by {name}".</summary>
    public string ArticlesHeading { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(string authorSlug, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(authorSlug);

        var notFound = await LoadDocumentAsync(AuthorPathPrefix + authorSlug + AuthorPathSuffix, cancellationToken);
        if (notFound is not null)
        {
            return notFound;
        }

        if (Document.FrontMatter.Type != ContentFileType.Author)
        {
            return NotFound();
        }

        Name = Document.FrontMatter.Title;
        BodyView = new ContentBodyViewModel(Document.Body, 0);

        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, HomePath),
            new BreadcrumbEntry(text["BreadcrumbAbout"].Value, AboutPath),
            new BreadcrumbEntry(Name, null),
        ];
        BreadcrumbTrail = [.. Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path))];

        // No job title: the rule "the first line of the body, when it is one short sentence" needs its length limit in
        // configuration (decision TECH-13), and this task owns no configuration fragment for it.
        foreach (var node in profilePageNodeBuilder.Build(Metadata, Name, jobTitle: null, sameAsUrls: []))
        {
            Metadata.StructuredData.Add(node);
        }

        IReadOnlyList<ContentSummary> articles = await navigationService.AreArticlesServedAsync(cancellationToken)
            ? await contentDocuments.ListAsync(ContentType.Article, ArticleListPageNumber, cancellationToken)
            : [];
        ArticleLinks = await BuildArticleLinksAsync(articles.Where(article => string.Equals(article.AuthorSlug, authorSlug, StringComparison.Ordinal)), cancellationToken);
        ArticlesHeading = text["ArticlesHeading", Name].Value;

        return Page();
    }

    private async Task<IReadOnlyList<GlossaryLink>> BuildArticleLinksAsync(IEnumerable<ContentSummary> articles, CancellationToken cancellationToken)
    {
        var games = await gameListQuery.GetAsync(cancellationToken);
        var links = new List<GlossaryLink>();
        foreach (var article in GameGroups.Create(articles, article => article.GameSlug, games).SelectMany(group => group.Entries))
        {
            var document = await contentDocuments.GetByUrlPathAsync(article.UrlPath, cancellationToken);
            var picture = document is null ? null : await showcaseBuilder.BuildPictureAsync(document, cancellationToken);
            links.Add(new GlossaryLink(article.Title, article.UrlPath, picture?.ImageKey, picture?.Tint));
        }

        return links;
    }
}
