using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Embeds;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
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
    StatisticsPicturesBuilder picturesBuilder,
    StatisticsCardsBuilder cardsBuilder,
    IDatasetNodeBuilder datasetNodeBuilder,
    IAbsoluteUrlBuilder absoluteUrlBuilder,
    EmbedLinks embedLinks,
    IDisplayFormatter formatter,
    IStringLocalizer<EmbedModule> embedText,
    IStringLocalizer<StatisticsTopicModel> text) : EditorialPageModel(contentDocumentService, pagePatternBuilder)
{
    private const int InContentSlotCount = 1;

    private readonly IPagePatternBuilder patterns = pagePatternBuilder;

    public ContentBodyViewModel BodyView { get; private set; } = null!;

    public StageContent Stage { get; private set; } = null!;

    /// <summary>The bars and item cards between the stage and the text.</summary>
    public StatisticsPictures Pictures { get; private set; } = null!;

    /// <summary>The sentence to cite the page with.</summary>
    public string Citation { get; private set; } = string.Empty;

    /// <summary>The chart of the index other sites may show, or null.</summary>
    public EmbedOfferModel? ChartOffer { get; private set; }

    /// <summary>The other statistics pages.</summary>
    public IReadOnlyList<StatisticsCard> OtherTopics { get; private set; } = [];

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
        Citation = text[
            "Citation",
            embedLinks.SiteName,
            frontMatter.Title,
            formatter.FormatDate(new DateTimeOffset(statistics.AsOfUtc ?? Document.ModifiedAtUtc, TimeSpan.Zero)),
            absoluteUrlBuilder.Build(Document.UrlPath)].Value;
        ChartOffer = await BuildChartOfferAsync(topic.IndexSlug, cancellationToken);
        OtherTopics = await cardsBuilder.BuildAsync(topic, cancellationToken);

        Stage = await stageBuilder.BuildAsync(topic, statistics, Document, trail, cancellationToken);
        Pictures = await picturesBuilder.BuildAsync(topic, statistics, cancellationToken);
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

        Metadata.OpenGraph.Card = new PageShareCard(frontMatter.Title, await ShareCardTilesAsync(cancellationToken));
        return Page();
    }

    /// <summary>The items on the page with their prices; a page about marketplaces has none and shows well-known items without a price.</summary>
    private async Task<IEnumerable<PageShareCardTile>> ShareCardTilesAsync(CancellationToken cancellationToken) =>
        Pictures.Rows is [var first, ..]
            ? formatter.Priced(first.Items)
            : (await statisticsQuery.GetMostExpensiveSkinsAsync(PageShareCard.DefaultTileCount, cancellationToken))
                .Select(item => new PageShareCardTile(item.ImageSourceUrl));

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
