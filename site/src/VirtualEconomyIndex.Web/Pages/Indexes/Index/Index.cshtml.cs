using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Dataset;

namespace VirtualEconomyIndex.Web.Pages.Indexes.Index;

/// <summary>The index page <c>/indexes/{index}/</c> (task WEB-040; product specification section 3.14).</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Index)]
public sealed class IndexModel(
    IIndexPageQuery indexPageQuery,
    IIndexListQuery indexListQuery,
    IndexChartDataFactory chartDataFactory,
    IPageSectionLoader<IndexPageContext> sectionLoader,
    IndexPageBodyBuilder bodyBuilder,
    IndexTexts indexTexts,
    GearSetReader gearSetReader,
    IPagePatternBuilder pagePatternBuilder,
    IDatasetNodeBuilder datasetNodeBuilder,
    ShareCardLinks shareCardLinks,
    IOptions<IndexPageOptions> options,
    IStringLocalizer<IndexModel> text) : PublicPageModel
{
    private const string IndexListPath = "/indexes/";

    public string Heading { get; private set; } = string.Empty;

    public IndexPageBodyModel Body { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(string indexSlug, string? range, CancellationToken cancellationToken)
    {
        if (!ItemPageContextFactory.TryParseRange(range, out var chartRange))
        {
            return NotFound();
        }

        var page = await indexPageQuery.GetIncludingDraftAsync(indexSlug, cancellationToken);
        if (page is null)
        {
            return NotFound();
        }

        var index = page.Index;
        var chart = await chartDataFactory.CreateAsync(
            index.Identifier, index.Slug, index.Name, chartRange, bodyBuilder.UnitOf(index.Slug), cancellationToken);
        var sections = await sectionLoader.LoadAsync(new IndexPageContext(page, chartRange), cancellationToken);
        var indexes = await indexListQuery.GetAsync(cancellationToken);

        FillMetadata(page);
        Body = bodyBuilder.Build(
            page,
            chart,
            sections,
            await ReadOthersAsync(index, cancellationToken),
            indexTexts.BorrowedPicturesOf(index.Slug, indexes.Indexes),
            Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList());
        return Page();
    }

    /// <summary>The other sets of the same game, then the leading sets of other games.</summary>
    private async Task<IReadOnlyList<GearSet>> ReadOthersAsync(IndexPageIndexReadModel index, CancellationToken cancellationToken) =>
        [.. (await gearSetReader.ReadAsync(cancellationToken))
            .Where(set => set.Slug != index.Slug)
            .OrderBy(set => set.GameSlug == index.GameSlug ? 0 : 1)
            .Take(options.Value.OtherIndexCount)];

    private void FillMetadata(IndexPageReadModel page)
    {
        var index = page.Index;
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["indexName"] = index.Name,
            ["definition"] = bodyBuilder.Definition(index.Slug),
        };
        Heading = pagePatternBuilder.BuildHeading(PagePatternType.Index, values);

        ViewData[LayoutViewDataKeys.CurrentGameSlug] = index.GameSlug;
        this.SetPageType(WebPageTypes.Index);
        Metadata.Title = pagePatternBuilder.BuildTitle(PagePatternType.Index, values);
        Metadata.Description = pagePatternBuilder.BuildDescription(PagePatternType.Index, values);
        Metadata.CanonicalPath = IndexPageBodyBuilder.IndexPath(index.Slug);
        Metadata.IndexState = page.IndexState;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["BreadcrumbIndexes"].Value, IndexListPath),
            new BreadcrumbEntry(index.Name, null),
        ];
        Metadata.CacheTags.Add(CacheTags.Index(index.Identifier));
        Metadata.ContentModifiedAtUtc = index.CurrentValueAtUtc;
        if (index.CurrentValue is not null)
        {
            Metadata.OpenGraph.ImagePath = shareCardLinks.ForIndex(index.Slug);
            Metadata.OpenGraph.ImageAlternativeText = index.Name;
        }

        // Before the first value there is no data to describe.
        if (index.CurrentValue is null && page.LastFinalClose is null)
        {
            return;
        }

        var facts = new DatasetFacts(
            Name: index.Name,
            Description: Metadata.Description,
            Path: Metadata.CanonicalPath,
            FirstDate: index.BaseDate,
            VariableMeasured: index.Name,
            MethodologyPath: page.MethodologyPath,
            DownloadUrl: bodyBuilder.DownloadUrl(index.Slug));
        foreach (var node in datasetNodeBuilder.Build(Metadata, facts))
        {
            Metadata.StructuredData.Add(node);
        }
    }
}
