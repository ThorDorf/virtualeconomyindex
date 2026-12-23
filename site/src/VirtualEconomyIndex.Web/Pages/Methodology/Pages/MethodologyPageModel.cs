using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Article;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Methodology.Pages;

/// <summary><c>/methodology/{metricSlug}/</c>: one metric's file in <c>content/methodology/</c> (task WEB-012, specification section 3.19).</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class MethodologyPageModel : EditorialPageModel
{
    /// <summary>The URL slug of the only game whose tools exist (decisions section 5); a file for all games has no single tool folder.</summary>
    private const string Cs2GameSlug = "cs2";

    private readonly IPagePatternBuilder pagePatternBuilder;
    private readonly IWebPageNodeBuilder webPageNodeBuilder;
    private readonly IArticleNodeBuilder? articleNodeBuilder;
    private readonly IStringLocalizer<MethodologyPageModel> text;
    private readonly IOptions<ContentOptions> contentOptions;

    public MethodologyPageModel(
        IContentDocumentService contentDocumentService,
        IPagePatternBuilder pagePatternBuilder,
        IWebPageNodeBuilder webPageNodeBuilder,
        IStringLocalizer<MethodologyPageModel> text,
        IOptions<ContentOptions> contentOptions,
        IArticleNodeBuilder? articleNodeBuilder = null)
        : base(contentDocumentService, pagePatternBuilder)
    {
        ArgumentNullException.ThrowIfNull(pagePatternBuilder);
        ArgumentNullException.ThrowIfNull(webPageNodeBuilder);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(contentOptions);

        this.pagePatternBuilder = pagePatternBuilder;
        this.webPageNodeBuilder = webPageNodeBuilder;
        this.articleNodeBuilder = articleNodeBuilder;
        this.text = text;
        this.contentOptions = contentOptions;
    }

    /// <summary>The trail of the visible breadcrumb: Home, Methodology, the metric.</summary>
    public IReadOnlyList<BreadcrumbEntry> Trail => Metadata.Breadcrumb;

    /// <summary>The H1: <c>How {metric} is calculated</c> (playbook section 3.2), or the title of a page that is not about one metric.</summary>
    public string Heading { get; private set; } = string.Empty;

    /// <summary>The metric's name: the front matter title without its trailing <c>: methodology</c>.</summary>
    public string MetricName { get; private set; } = string.Empty;

    /// <summary>The date of the last material change.</summary>
    public DateOnly LastUpdated { get; private set; }

    /// <summary>The change log rows, newest first as the file lists them; empty when the file has none.</summary>
    public IReadOnlyList<ContentChangelogEntry> Changelog { get; private set; } = [];

    /// <summary>The links of the "Related metrics" block: glossary terms, then tools.</summary>
    public IReadOnlyList<RelatedLink> RelatedLinks { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(string metricSlug, CancellationToken cancellationToken)
    {
        var notFound = await LoadDocumentAsync(MethodologyPaths.Metric(metricSlug), cancellationToken);
        if (notFound is not null)
        {
            return notFound;
        }

        var frontMatter = Document.FrontMatter;
        this.SetPageType(WebPageTypes.Methodology);

        MetricName = ExtractMetricName(frontMatter.Title);
        var values = new Dictionary<string, string>
        {
            ["metric"] = MetricName,
            ["summary"] = frontMatter.Description,
        };
        // Some pages explain rules instead of one metric. The title of such a file has no ": methodology" and is used as it is.
        var isMetric = MetricName.Length < frontMatter.Title.Length;
        Metadata.Title = isMetric
            ? pagePatternBuilder.BuildTitle(PagePatternType.Methodology, values)
            : pagePatternBuilder.FinishHandWrittenTitle(frontMatter.Title);
        Metadata.Description = pagePatternBuilder.BuildDescription(PagePatternType.Methodology, values);
        Heading = isMetric
            ? pagePatternBuilder.BuildHeading(
                PagePatternType.Methodology,
                new Dictionary<string, string> { ["metric"] = LowerCaseFirstWord(MetricName), ["summary"] = frontMatter.Description })
            : frontMatter.Title;

        LastUpdated = DateOnly.FromDateTime(Document.ModifiedAtUtc);
        Changelog = frontMatter.Changelog;
        RelatedLinks = BuildRelatedLinks(frontMatter);

        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["BreadcrumbMethodology"].Value, MethodologyPaths.Hub),
            new BreadcrumbEntry(MetricName, null),
        ];

        Metadata.StructuredData.Add(BuildStructuredData(frontMatter));
        return Page();
    }

    private System.Text.Json.Nodes.JsonObject BuildStructuredData(ContentFrontMatter frontMatter)
    {
        if (articleNodeBuilder is null)
        {
            return webPageNodeBuilder.Build(Metadata);
        }

        var modifiedAtUtc = Document.ModifiedAtUtc;
        var publishedAtUtc = frontMatter.Published?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) ?? modifiedAtUtc;
        return articleNodeBuilder.Build(new ArticleFacts(
            Heading,
            Metadata.Description,
            Metadata.CanonicalPath,
            [],
            publishedAtUtc,
            modifiedAtUtc,
            AuthorName: null,
            AuthorPath: null));
    }

    private string ExtractMetricName(string title)
    {
        var suffix = text["TitleSuffix"].Value;
        return title.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) && title.Length > suffix.Length
            ? title[..^suffix.Length].TrimEnd()
            : title;
    }

    /// <summary>
    /// Lower-cases the first letter of a name that begins with a capitalised word ("Reference price" becomes "reference price"),
    /// and leaves a name that begins with an acronym or a number ("VEI CS2 100") as it is.
    /// </summary>
    private static string LowerCaseFirstWord(string name)
    {
        if (name.Length < 2 || !char.IsUpper(name[0]) || !char.IsLower(name[1]))
        {
            return name;
        }

        return char.ToLowerInvariant(name[0]) + name[1..];
    }

    private List<RelatedLink> BuildRelatedLinks(ContentFrontMatter frontMatter)
    {
        var gameSlug = frontMatter.Game == ContentGame.Cs2 ? Cs2GameSlug : null;
        var links = frontMatter.RelatedTerms
            .Select(slug => new RelatedLink(slug.Replace('-', ' '), MethodologyPaths.GlossaryTerm(slug)))
            .ToList();
        if (gameSlug is not null)
        {
            links.AddRange(frontMatter.RelatedTools.Select(slug => new RelatedLink(slug.Replace('-', ' '), MethodologyPaths.Tool(gameSlug, slug))));
        }

        links.RemoveAll(link => contentOptions.Value.IsUnpublished(link.Path));
        return links;
    }
}

/// <summary>One link of the related block: its visible text and its path.</summary>
public sealed record RelatedLink(string Text, string Path);
