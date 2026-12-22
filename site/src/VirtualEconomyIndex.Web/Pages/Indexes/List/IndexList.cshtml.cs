using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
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
    IDisplayFormatter formatter,
    IOptions<IndexPageOptions> indexOptions,
    IStringLocalizer<IndexListModel> text) : PublicPageModel
{
    private const string ListPath = "/indexes/";

    public IReadOnlyList<IndexListRow> Rows { get; private set; } = [];

    public string MethodologyPath => indexOptions.Value.IndexMethodologyPath;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var read = await indexListQuery.GetAsync(cancellationToken);
        var rows = new List<IndexListRow>();
        foreach (var index in read.Indexes)
        {
            var path = IndexPageBodyBuilder.IndexPath(index.Slug);
            var state = await indexStates.ResolveAsync(path, cancellationToken);
            var value = index.CurrentValue is not { } current
                ? null
                : indexPageBodyBuilder.UnitOf(index.Slug) == ChartUnit.Currency
                    ? formatter.FormatMarketValue(current)
                    : formatter.FormatIndexValue(current);
            rows.Add(new IndexListRow(index, state == IndexState.Hidden ? null : path, value, indexPageBodyBuilder.Definition(index.Slug)));
            Metadata.CacheTags.Add(CacheTags.Index(index.Identifier));
        }

        Rows = rows;

        this.SetPageType(WebPageTypes.IndexList);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle"].Value);
        Metadata.Description = text["Description"].Value;
        Metadata.CanonicalPath = ListPath;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.ContentModifiedAtUtc = read.Indexes.Max(index => index.CurrentValueAtUtc);
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["BreadcrumbIndexes"].Value, null),
        ];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata, description: Metadata.Description));

        return Page();
    }
}
