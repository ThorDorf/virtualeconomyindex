using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ArticleLayout;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Embeds;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Pages.Learn.Articles;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Dataset;

namespace VirtualEconomyIndex.Web.Pages.Statistics.Topic;

/// <summary>
/// <c>/statistics/{topicSlug}/</c>: figures to quote, renewed with the prices, around a hand-written text, and the sentence to
/// cite them with (task WEB-050, specification section 3.15). A topic without figures or without a published text is a 404.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class StatisticsTopicModel(
    IContentDocumentService contentDocumentService,
    IPagePatternBuilder pagePatternBuilder,
    IStatisticsQuery statisticsQuery,
    IIndexPageQuery indexPageQuery,
    StatisticsStageBuilder stageBuilder,
    StatisticFigureText figureText,
    IDatasetNodeBuilder datasetNodeBuilder,
    IAbsoluteUrlBuilder absoluteUrlBuilder,
    EmbedLinks embedLinks,
    IDisplayFormatter formatter,
    IStringLocalizer<EmbedModule> embedText,
    IStringLocalizer<StatisticsTopicModel> text) : EditorialPageModel(contentDocumentService, pagePatternBuilder)
{
    private const int InContentSlotCount = 1;

    private readonly IContentDocumentService contentDocuments = contentDocumentService;
    private readonly IPagePatternBuilder patterns = pagePatternBuilder;

    public ContentBodyViewModel BodyView { get; private set; } = null!;

    /// <summary>The figures above the text; one without a value is left out.</summary>
    public IReadOnlyList<StatisticsTile> Tiles { get; private set; } = [];

    public string MethodologyPath { get; private set; } = string.Empty;

    /// <summary>The sentence to cite the page with.</summary>
    public string Citation { get; private set; } = string.Empty;

    /// <summary>The chart of the index other sites may show, or null.</summary>
    public EmbedOfferModel? ChartOffer { get; private set; }

    /// <summary>The other statistics pages.</summary>
    public IReadOnlyList<StatisticsLink> OtherTopics { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(string topicSlug, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(topicSlug);

        if (await LoadDocumentAsync(StatisticsPaths.Topic(topicSlug), cancellationToken) is { } notFound)
        {
            return notFound;
        }

        var topic = StatisticsTopicDescriptor.Find(topicSlug);
        var statistics = topic is null ? null : await statisticsQuery.GetAsync(topicSlug, cancellationToken);
        if (topic is null || statistics is null)
        {
            return NotFound();
        }

        var frontMatter = Document.FrontMatter;
        this.SetPageType(WebPageTypes.Statistics);
        Metadata.CacheTags.Add(CacheTags.PricesAll);
        Metadata.Title = patterns.BuildTitle(PagePatternType.Statistics, new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["topic"] = frontMatter.Title,
            ["year"] = (statistics.AsOfUtc ?? Document.ModifiedAtUtc).Year.ToString(CultureInfo.InvariantCulture),
        });
        if (statistics.Figures.All(figure => !figure.HasValue))
        {
            // A page of figures without a figure is no answer to a search.
            Metadata.IndexState = IndexState.NoIndex;
        }

        Metadata.Breadcrumb = [new BreadcrumbEntry(text["Home"].Value, "/"), new BreadcrumbEntry(frontMatter.Title, null)];
        IReadOnlyList<BreadcrumbItem> trail = [.. Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path))];

        BodyView = new ContentBodyViewModel(Document.Body, InContentSlotCount);
        MethodologyPath = topic.MethodologyPath;
        Tiles =
        [
            .. topic.TileFigures
                .Select(name => (Name: name, Figure: statistics.Figures.First(figure => figure.Key == topic.Key(name))))
                .Where(tile => tile.Figure.HasValue)
                .Select(tile => new StatisticsTile(text["Label." + tile.Name].Value, figureText.Format(tile.Figure)!)),
        ];
        Citation = text[
            "Citation",
            embedLinks.SiteName,
            frontMatter.Title,
            formatter.FormatDate(new DateTimeOffset(statistics.AsOfUtc ?? Document.ModifiedAtUtc, TimeSpan.Zero)),
            absoluteUrlBuilder.Build(Document.UrlPath)].Value;
        ChartOffer = await BuildChartOfferAsync(topic.IndexSlug, cancellationToken);
        OtherTopics = await ReadOtherTopicsAsync(topic, cancellationToken);

        ViewData[ArticleLayoutModel.ViewDataKey] = await BuildLayoutAsync(topic, statistics, trail, cancellationToken);
        foreach (var node in datasetNodeBuilder.Build(Metadata, new DatasetFacts(
            frontMatter.Title,
            frontMatter.Description,
            Document.UrlPath,
            frontMatter.Published ?? DateOnly.FromDateTime(Document.ModifiedAtUtc),
            text["Measured." + topic.Slug].Value,
            topic.MethodologyPath,
            DownloadUrl: null)))
        {
            Metadata.StructuredData.Add(node);
        }

        return Page();
    }

    private async Task<IReadOnlyList<StatisticsLink>> ReadOtherTopicsAsync(StatisticsTopicDescriptor topic, CancellationToken cancellationToken)
    {
        var links = new List<StatisticsLink>();
        foreach (var other in StatisticsTopicDescriptor.All.Where(other => other != topic))
        {
            if (await contentDocuments.GetByUrlPathAsync(StatisticsPaths.Topic(other.Slug), cancellationToken) is { } document)
            {
                links.Add(new StatisticsLink(document.FrontMatter.Title, document.FrontMatter.Description, document.UrlPath));
            }
        }

        return links;
    }

    private async Task<ArticleLayoutModel> BuildLayoutAsync(
        StatisticsTopicDescriptor topic, StatisticsReadModel statistics, IReadOnlyList<BreadcrumbItem> trail, CancellationToken cancellationToken)
    {
        var frontMatter = Document.FrontMatter;
        var publishedOn = new DateTimeOffset(frontMatter.Published?.ToDateTime(TimeOnly.MinValue) ?? Document.ModifiedAtUtc, TimeSpan.Zero);
        var author = string.IsNullOrEmpty(frontMatter.Author)
            ? null
            : (await contentDocuments.GetByUrlPathAsync(LearnPaths.Author(frontMatter.Author), cancellationToken))?.FrontMatter;
        return new ArticleLayoutModel(
            frontMatter.Title,
            trail,
            author?.Title ?? embedLinks.SiteName,
            frontMatter.Author ?? string.Empty,
            AuthorPortraitUrl: null,
            text["AuthorRole"].Value,
            author?.Description ?? text["PublisherBiography"].Value,
            publishedOn,
            statistics.AsOfUtc is { } asOfUtc && asOfUtc.Date > publishedOn.Date ? new DateTimeOffset(asOfUtc, TimeSpan.Zero) : null,
            Takeaways: [],
            [.. Document.Body.Headings.Select(heading => new ArticleHeading(heading.Text, heading.Identifier)), new ArticleHeading(text["CiteHeading"].Value, StatisticsStageBuilder.CitationAnchor[1..])],
            [.. frontMatter.Sources.Select(source => new ArticleLink(source.Title, source.Url))],
            Related: [],
            await stageBuilder.BuildAsync(topic, statistics, Document, trail, cancellationToken));
    }

    private async Task<EmbedOfferModel?> BuildChartOfferAsync(string? indexSlug, CancellationToken cancellationToken)
    {
        if (indexSlug is null || !embedLinks.IsEnabled || await indexPageQuery.GetAsync(indexSlug, cancellationToken) is not { Index.CurrentValue: not null } page)
        {
            return null;
        }

        var frame = EmbedLinks.IndexFrame(indexSlug);
        return new EmbedOfferModel(
            frame,
            embedLinks.Snippet(frame, IndexPageBodyBuilder.IndexPath(indexSlug), embedText["ChartTitle", page.Index.Name].Value),
            Citation: null);
    }
}
