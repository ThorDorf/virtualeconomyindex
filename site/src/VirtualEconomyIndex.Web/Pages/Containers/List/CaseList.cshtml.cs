using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Pagination;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.QueryParameters;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

namespace VirtualEconomyIndex.Web.Pages.Containers.List;

/// <summary>The case index above the case list: its tile and its 90 day chart.</summary>
public sealed record CaseIndexSection(string Name, string Path, string ValueText, decimal? ChangePercent7Days, GameHubIndexChart Chart);

/// <summary>The case list <c>/{game}/cases/</c> (task WEB-026; product specification section 3.6).</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class CaseListModel(
    IContainerListQuery containerListQuery,
    IIndexPageQuery indexPageQuery,
    IndexChartDataFactory chartDataFactory,
    IPagePatternBuilder pagePatternBuilder,
    ICanonicalPathBuilder canonicalPathBuilder,
    IItemListNodeBuilder itemListNodeBuilder,
    IDisplayFormatter formatter,
    IStringLocalizer<CaseListModel> text,
    IOptions<ContainerPagesOptions> options,
    IOptions<IndexPageOptions> indexOptions) : PublicPageModel
{
    /// <summary>The orders the read model supports; the first is the order of the bare URL.</summary>
    private static readonly IReadOnlyList<SortChoice> Choices =
    [
        new("released", "descending", "SortReleased"),
        new("name", "ascending", "SortName"),
        new("price", "descending", "SortPrice"),
        new("return", "descending", "SortReturn"),
    ];

    public ContainerListReadModel Read { get; private set; } = null!;

    public ListSort Sort { get; private set; } = null!;

    public string BarePath { get; private set; } = string.Empty;

    public string Heading { get; private set; } = string.Empty;

    public DateTime? DataUpdatedAtUtc { get; private set; }

    /// <summary><c>null</c> when the case index is not found or has no visible page.</summary>
    public CaseIndexSection? CaseIndex { get; private set; }

    public PaginationModel Pagination { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(string gameSlug, string? range, CancellationToken cancellationToken)
    {
        if (!PageNumberParser.TryParse(Request.Query, out var pageNumber)
            || ListSort.Parse(Request.Query, Choices) is not { } sort
            || !ItemPageContextFactory.TryParseRange(range, out var chartRange))
        {
            return NotFound();
        }

        var pageSize = options.Value.PageSize;
        if ((long)(pageNumber - 1) * pageSize > int.MaxValue)
        {
            return NotFound();
        }

        var order = sort.Current.Sort switch
        {
            "name" => ContainerListSort.NameAscending,
            "price" => ContainerListSort.PriceDescending,
            "return" => ContainerListSort.ReturnRatioDescending,
            _ => ContainerListSort.ReleasedOnDescending,
        };
        var read = await containerListQuery.GetAsync(gameSlug, order, new PagedRequest(pageNumber, pageSize), cancellationToken);
        if (read is null || PaginationWindow.Create(pageNumber, read.TotalCount, pageSize) is not { } window)
        {
            return NotFound();
        }

        Read = read;
        Sort = sort;
        BarePath = GameHubPaths.Cases(read.Game.Slug);
        Heading = text["Heading", read.Game.Name].Value;
        DataUpdatedAtUtc = read.Containers.Max(container => container.ReferencePrice?.ObservedAtUtc);
        Pagination = new PaginationModel(window.CurrentPage, window.TotalPages, sort.BuildPath(BarePath, sort.Current), pageSize);
        CaseIndex = await BuildCaseIndexAsync(chartRange, cancellationToken);
        FillMetadata(read, pageNumber);
        return Page();
    }

    public static string CasePath(string gameSlug, string caseSlug) => GameHubPaths.Cases(gameSlug) + caseSlug + "/";

    private async Task<CaseIndexSection?> BuildCaseIndexAsync(ChartRange range, CancellationToken cancellationToken)
    {
        var page = await indexPageQuery.GetAsync(options.Value.CaseIndexSlug, cancellationToken);
        if (page is null || page.IndexState == IndexState.Hidden)
        {
            return null;
        }

        var index = page.Index;
        var data = await chartDataFactory.CreateAsync(index.Identifier, index.Slug, index.Name, range, ChartUnit.IndexPoints, cancellationToken);
        var path = IndexPageBodyBuilder.IndexPath(index.Slug);
        var value = index.CurrentValue ?? page.LastFinalClose?.Value;
        var baseDate = formatter.FormatDate(new DateTimeOffset(index.BaseDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)));
        Metadata.CacheTags.Add(CacheTags.Index(index.Identifier));

        return new CaseIndexSection(
            index.Name,
            path,
            value is null ? string.Empty : formatter.FormatIndexValue(value.Value),
            page.Statistics.ChangePercent7Days,
            new GameHubIndexChart(
                index.Name,
                data,
                text["BaseStatement", formatter.FormatIndexValue(index.BaseValue), baseDate].Value,
                path + "#constituents",
                page.MethodologyPath ?? indexOptions.Value.IndexMethodologyPath));
    }

    private void FillMetadata(ContainerListReadModel read, int pageNumber)
    {
        var count = read.TotalCount.ToString(CultureInfo.InvariantCulture);

        this.SetPageType(WebPageTypes.ContainerList);
        this.SetGame(read.Game.Slug, read.Game.Identifier);
        Metadata.CacheTags.Add(CacheTags.Catalogue(read.Game.Identifier));
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle", read.Game.ShortName, count].Value, pageNumber);
        Metadata.Description = text["Description", read.TotalCount == 1 ? text["OneCase"].Value : text["ManyCases", count].Value].Value;
        Metadata.CanonicalPath = canonicalPathBuilder.Build(BarePath, Request.Query);
        Metadata.IndexState = IndexState.Indexable;
        Metadata.ContentModifiedAtUtc = DataUpdatedAtUtc;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(read.Game.Name, GameHubPaths.Hub(read.Game.Slug)),
            new BreadcrumbEntry(text["BreadcrumbCases"].Value, null),
        ];
        var entries = read.Containers.Select(container => new ItemListEntry(container.ItemName, CasePath(read.Game.Slug, container.Slug))).ToList();
        var firstPosition = ((pageNumber - 1) * options.Value.PageSize) + 1;
        foreach (var node in itemListNodeBuilder.Build(Metadata, Heading, read.TotalCount, entries, firstPosition))
        {
            Metadata.StructuredData.Add(node);
        }
    }
}
