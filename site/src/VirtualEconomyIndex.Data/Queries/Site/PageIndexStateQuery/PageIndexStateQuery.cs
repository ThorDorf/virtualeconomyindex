using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Site;
#pragma warning restore IDE0130

internal sealed partial class PageIndexStateQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery) : IPageIndexStateQuery
{
    private const string CachePolicyName = QueryCachePolicyNames.ItemList;

    public async Task<PageIndexStateReadModel?> GetAsync(string urlPath, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(urlPath);

        // One page asks for the states of up to 80 list pages (navigation, breadcrumb, sections). There are a few hundred
        // of them, so they are read together; only item, variant, case and collection pages are read one by one.
        if (!EntityPath().IsMatch(urlPath))
        {
            var listPages = await cachedQuery.GetOrCreateAsync(
                "page-index-states:list-pages",
                CachePolicyName,
                [CacheTags.Sitemap],
                ReadListPagesAsync,
                cancellationToken);
            if (listPages!.TryGetValue(urlPath, out var state))
            {
                return state;
            }
        }

        return await cachedQuery.GetOrCreateAsync(
            $"page-index-state:{urlPath}",
            CachePolicyName,
            [CacheTags.Sitemap],
            token => ReadAsync(urlPath, token),
            cancellationToken);
    }

    [GeneratedRegex("^/[a-z0-9-]+/(?:items|cases|collections)/[a-z0-9-]+/", RegexOptions.CultureInvariant)]
    private static partial Regex EntityPath();

    private async Task<Dictionary<string, PageIndexStateReadModel>?> ReadListPagesAsync(CancellationToken cancellationToken)
    {
        PageType[] entityPageTypes = [PageType.Item, PageType.Variant, PageType.Container, PageType.Collection];
        var listPageTypes = Enum.GetValues<PageType>().Except(entityPageTypes).ToList();
        return await Select(context.Set<PageIndexState>().Where(state => listPageTypes.Contains(state.PageType)))
            .ToDictionaryAsync(state => state.UrlPath, StringComparer.Ordinal, cancellationToken);
    }

    private Task<PageIndexStateReadModel?> ReadAsync(string urlPath, CancellationToken cancellationToken)
    {
        // One statement: the unique index uq_page_index_states_url_path.
        return Select(context.Set<PageIndexState>().Where(state => state.UrlPath == urlPath)).FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>A left join to release_cohorts through the Cohort navigation (a null cohort gives null cohort members).</summary>
    private static IQueryable<PageIndexStateReadModel> Select(IQueryable<PageIndexState> states)
    {
        return states
            .AsNoTracking()
            .Select(state => new PageIndexStateReadModel(
                state.Identifier,
                state.PageType,
                state.GameIdentifier,
                state.EntityIdentifier,
                state.UrlPath,
                state.State,
                state.PassesDataQuality,
                state.Cohort == null ? null : state.Cohort.CohortNumber,
                state.Cohort == null ? null : state.Cohort.Status,
                state.ReleasedAtUtc,
                state.PrunedAtUtc != null,
                state.ContentChangedAtUtc,
                state.SitemapFileName));
    }
}
