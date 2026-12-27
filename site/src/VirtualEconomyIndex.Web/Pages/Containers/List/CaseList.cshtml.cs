using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.Pagination;
using VirtualEconomyIndex.Web.Components.PriceChart;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.ShareCards;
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
    IItemPictureColour pictureColour,
    IOptions<ContainerPagesOptions> options) : PublicPageModel
{
    private const int IndexDecimals = 2;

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

    /// <summary>The opening: the case index on its own line, or only the heading when the index has no visible page.</summary>
    public StageContent Stage { get; private set; } = null!;

    /// <summary>The containers as cards; one without a price has no page, so its card has no link.</summary>
    public IReadOnlyList<ItemGridEntry> Cards { get; private set; } = [];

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
        if (read is not { TotalCount: > 0 } || PaginationWindow.Create(pageNumber, read.TotalCount, pageSize) is not { } window)
        {
            return NotFound();
        }

        Read = read;
        Sort = sort;
        BarePath = GameHubPaths.Cases(read.Game.Slug);
        Heading = text["Heading", read.Game.Name].Value;
        DataUpdatedAtUtc = read.Containers.Max(container => container.ReferencePrice?.ObservedAtUtc);
        Pagination = new PaginationModel(window.CurrentPage, window.TotalPages, sort.BuildPath(BarePath, sort.Current), pageSize);
        // A page opens with the containers that have something to show; the order within both halves is that of the list.
        Cards = read.Containers.OrderBy(container => container.ReferencePrice is null || string.IsNullOrEmpty(container.ImageSourceUrl)).Select(container => new ItemGridEntry(
            container.ItemName,
            container.ReferencePrice is null ? null : CasePath(read.Game.Slug, container.Slug),
            container.ImageSourceUrl,
            container.ReferencePrice?.Amount,
            container.ChangePercent7Days,
            text["CardWindow"].Value,
            Note: container.ExpectedValue is { } value ? text["CardNote", formatter.FormatPrice(value)].Value : null)).ToList();
        FillMetadata(read, pageNumber);
        Stage = await BuildStageAsync(read, chartRange, cancellationToken);
        Metadata.OpenGraph.Card = new PageShareCard(Heading, formatter.Priced(Cards));
        return Page();
    }

    public static string CasePath(string gameSlug, string caseSlug) => GameHubPaths.Cases(gameSlug) + caseSlug + "/";

    private async Task<StageContent> BuildStageAsync(ContainerListReadModel read, ChartRange range, CancellationToken cancellationToken)
    {
        // The picture is the dearest case of the page: the one a visitor is most likely to know.
        var pictured = read.Containers
            .Where(container => container.ReferencePrice is not null && !string.IsNullOrWhiteSpace(container.ImageSourceUrl))
            .MaxBy(container => container.ReferencePrice!.Amount);
        var stage = new StageContent(
            Heading,
            Lead: text["Introduction"].Value,
            ImageKey: pictured?.ImageSourceUrl,
            ImageAlternativeText: pictured?.ItemName ?? string.Empty,
            Tint: pictureColour.GetHueStep(pictured?.ImageSourceUrl),
            UpdatedAt: ToOffset(DataUpdatedAtUtc),
            Trail: Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList());

        var page = await indexPageQuery.GetAsync(options.Value.CaseIndexSlug, cancellationToken);
        var value = page?.Index.CurrentValue ?? page?.LastFinalClose?.Value;
        if (page is null || page.IndexState == IndexState.Hidden || value is null)
        {
            return stage;
        }

        var index = page.Index;
        var data = await chartDataFactory.CreateAsync(index.Identifier, index.Slug, index.Name, range, ChartUnit.IndexPoints, cancellationToken);
        Metadata.CacheTags.Add(CacheTags.Index(index.Identifier));

        return stage with
        {
            Number = formatter.FormatIndexValue(value.Value),
            ChangePercent = PeriodChange.IsLine(data.Points) ? null : page.Statistics.ChangePercent7Days,
            ChangeWindow = text["StageWindow"].Value,
            Note = index.Name,
            Points = IndexPageBodyBuilder.EndAtCurrentValue(data.Points, index.CurrentValue, index.CurrentValueAtUtc),
            PointFormat = new StageNumberFormat(string.Empty, IndexDecimals),
            Choices = PeriodChange.IsLine(data.Points) ? BuildRanges(range) : [],
            ChoicesLabel = text["RangeLabel"].Value,
            ActionText = text["StageAction"].Value,
            ActionUrl = IndexPageBodyBuilder.IndexPath(index.Slug),
        };
    }

    /// <summary>The ranges as links to the bare list; the default range is its bare address.</summary>
    private List<ChoiceItem> BuildRanges(ChartRange current) =>
        new[] { ChartRange.SevenDays, ChartRange.ThirtyDays, ChartRange.NinetyDays }
            .Select(range => new ChoiceItem(
                text["Range" + range].Value,
                range == ChartRangeLinks.Default ? BarePath : BarePath + "?" + ChartRangeLinks.RangeParameter + "=" + ChartRangeLinks.Value(range),
                range == current))
            .ToList();

    private static DateTimeOffset? ToOffset(DateTime? utc) =>
        utc is { } value ? new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc)) : null;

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
        var entries = read.Containers
            .Where(container => container.ReferencePrice is not null)
            .Select(container => new ItemListEntry(container.ItemName, CasePath(read.Game.Slug, container.Slug))).ToList();
        var firstPosition = ((pageNumber - 1) * options.Value.PageSize) + 1;
        foreach (var node in itemListNodeBuilder.Build(Metadata, Heading, read.TotalCount, entries, firstPosition))
        {
            Metadata.StructuredData.Add(node);
        }
    }
}
