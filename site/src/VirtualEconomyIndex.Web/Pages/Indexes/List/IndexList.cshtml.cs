using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Indexes.List;

/// <summary>One index of the list. <paramref name="Path"/> is <c>null</c> while the index page is not served.</summary>
public sealed record IndexListRow(IndexListEntryReadModel Index, string? Path, string? ValueText, string Definition);

/// <summary>The index list <c>/indexes/</c> (task WEB-039; product specification section 3.14).</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Index)]
public sealed class IndexListModel(
    IIndexListQuery indexListQuery,
    IPageIndexStateResolver indexStates,
    IndexPageBodyBuilder indexPageBodyBuilder,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IOptions<IndexPageOptions> indexOptions,
    IStringLocalizer<IndexListModel> text) : PublicPageModel
{
    private const string ListPath = "/indexes/";

    public IReadOnlyList<IndexListRow> Rows { get; private set; } = [];

    /// <summary>The first index with a value, on its own line; <c>null</c> without one.</summary>
    public StageContent? Stage { get; private set; }

    /// <summary>The indexes that do not stand on the stage.</summary>
    public IReadOnlyList<ItemGraphTileContent> Tiles { get; private set; } = [];

    public IReadOnlyList<BreadcrumbItem> Trail => Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList();

    public string MethodologyPath => indexOptions.Value.IndexMethodologyPath;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var read = await indexListQuery.GetAsync(cancellationToken);
        var rows = new List<IndexListRow>();
        foreach (var index in read.Indexes)
        {
            var path = IndexPageBodyBuilder.IndexPath(index.Slug);
            var state = await indexStates.ResolveAsync(path, cancellationToken);
            var value = index.CurrentValue is { } current ? indexPageBodyBuilder.FormatValue(index.Slug, current) : null;
            rows.Add(new IndexListRow(index, state == IndexState.Hidden ? null : path, value, indexPageBodyBuilder.Definition(index.Slug)));
            Metadata.CacheTags.Add(CacheTags.Index(index.Identifier));
        }

        // An index that has no value yet would be a row of dashes, so it appears with its first close.
        Rows = [.. rows.Where(row => row.ValueText is not null)];
        var hasValue = Rows.Count > 0;

        this.SetPageType(WebPageTypes.IndexList);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle"].Value);
        Metadata.Description = text["Description"].Value;
        Metadata.CanonicalPath = ListPath;
        Metadata.IndexState = hasValue ? IndexState.Indexable : IndexState.NoIndex;
        Metadata.ContentModifiedAtUtc = read.Indexes.Max(index => index.CurrentValueAtUtc);
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["BreadcrumbIndexes"].Value, null),
        ];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata, description: Metadata.Description));

        var headline = rows.FirstOrDefault(row => row.ValueText is not null);
        Stage = headline is null ? null : BuildStage(headline);
        Tiles = indexPageBodyBuilder.BuildTilesOf(read.Indexes.Where(index => index.Identifier != headline?.Index.Identifier));

        return Page();
    }

    private StageContent BuildStage(IndexListRow row)
    {
        var index = row.Index;
        var closes = index.Sparkline.Select(point => new ChartPoint(point.Date, point.Value)).ToList();

        return indexPageBodyBuilder.BuildStage(
            index.Slug,
            text["Heading"].Value,
            Trail,
            IndexPageBodyBuilder.EndAtCurrentValue(closes, index.CurrentValue, index.CurrentValueAtUtc),
            row.ValueText,
            index.Change24HoursPercent,
            text[indexPageBodyBuilder.UnitOf(index.Slug) == ChartUnit.Currency ? "StageNoteDollars" : "StageNote", index.Name].Value,
            index.CurrentValueAtUtc) with
        {
            ActionText = text["StageButton"].Value,
            ActionUrl = row.Path,
        };
    }
}
