using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Indexes.List;

/// <summary>The index list <c>/indexes/</c> (task WEB-039; product specification section 3.14): one panel per index with a value.</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Index)]
public sealed class IndexListModel(
    IIndexListQuery indexListQuery,
    GearSetReader gearSetReader,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IOptions<IndexPageOptions> indexOptions,
    IStringLocalizer<IndexListModel> text) : PublicPageModel
{
    private const string ListPath = "/indexes/";

    /// <summary>Every index with a value; an index appears with its first close.</summary>
    public IReadOnlyList<GearSet> Sets { get; private set; } = [];

    public string MethodologyPath => indexOptions.Value.IndexMethodologyPath;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var read = await indexListQuery.GetAsync(cancellationToken);
        foreach (var index in read.Indexes)
        {
            Metadata.CacheTags.Add(CacheTags.Index(index.Identifier));
        }

        Sets = [.. (await gearSetReader.ReadAsync(cancellationToken)).GroupBy(set => set.GameSlug).SelectMany(game => game)];

        this.SetPageType(WebPageTypes.IndexList);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle"].Value);
        Metadata.Description = text["Description"].Value;
        Metadata.CanonicalPath = ListPath;
        Metadata.IndexState = Sets.Count > 0 ? IndexState.Indexable : IndexState.NoIndex;
        Metadata.ContentModifiedAtUtc = read.Indexes.Max(index => index.CurrentValueAtUtc);
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["BreadcrumbIndexes"].Value, null),
        ];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata, description: Metadata.Description));
        Metadata.OpenGraph.Card = new PageShareCard(text["Heading"].Value, Sets.SelectMany(set => set.Pictures.Take(1).Select(picture => new PageShareCardTile(picture, set.LevelText))));
        return Page();
    }
}
