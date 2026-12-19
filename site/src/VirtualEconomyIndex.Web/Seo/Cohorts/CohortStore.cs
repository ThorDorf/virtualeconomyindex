using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Seo.Cohorts;

/// <summary>The <see cref="ICohortStore"/> on <see cref="VirtualEconomyIndexDbContext"/> (rule S7 exception for SEO-032).</summary>
public sealed class CohortStore(VirtualEconomyIndexDbContext context) : ICohortStore
{
    public async Task<IReadOnlyList<CohortSummary>> GetCohortsAsync(CancellationToken cancellationToken)
    {
        return await context.Set<ReleaseCohort>()
            .AsNoTracking()
            .OrderBy(cohort => cohort.CohortNumber)
            .Select(cohort => new CohortSummary(
                cohort.CohortNumber,
                cohort.Status,
                cohort.SizeLimit,
                cohort.PageCount,
                cohort.IndexedShare,
                cohort.OpenedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CohortPage>?> GetPagesAsync(short cohortNumber, CancellationToken cancellationToken)
    {
        var cohort = await context.Set<ReleaseCohort>()
            .AsNoTracking()
            .Where(candidate => candidate.CohortNumber == cohortNumber)
            .Select(candidate => new { candidate.Identifier, candidate.Status, candidate.SizeLimit })
            .SingleOrDefaultAsync(cancellationToken);
        if (cohort is null)
        {
            return null;
        }

        var pages = context.Set<PageIndexState>().AsNoTracking();
        if (cohort.Status == ReleaseCohortStatus.Planned)
        {
            pages = pages
                .Where(page => page.PassesDataQuality && page.CohortIdentifier == null && page.PrunedAtUtc == null)
                .OrderByDescending(page => page.ReleasePriority)
                .ThenBy(page => page.Identifier)
                .Take(cohort.SizeLimit);
        }
        else
        {
            pages = pages
                .Where(page => page.CohortIdentifier == cohort.Identifier)
                .OrderByDescending(page => page.ReleasePriority)
                .ThenBy(page => page.Identifier);
        }

        return await pages
            .Select(page => new CohortPage(page.UrlPath, page.PageType, page.DemandScore, page.InboundLinkCount))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool?> GetNewestLinkGraphCheckAsync(CancellationToken cancellationToken)
    {
        return await context.Set<LinkGraphReport>()
            .AsNoTracking()
            .OrderByDescending(report => report.ReportDate)
            .Select(report => (bool?)report.PassesCheck)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<CohortPageState?> GetPageStateAsync(string urlPath, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(urlPath);

        return await context.Set<PageIndexState>()
            .AsNoTracking()
            .Where(page => page.UrlPath == urlPath)
            .Select(page => new CohortPageState(page.UrlPath, page.State, page.PrunedAtUtc, page.PruneReason))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> SetStatusAsync(short cohortNumber, ReleaseCohortStatus status, DateTime? openedAtUtc, CancellationToken cancellationToken)
    {
        var cohort = await context.Set<ReleaseCohort>()
            .SingleOrDefaultAsync(candidate => candidate.CohortNumber == cohortNumber, cancellationToken);
        if (cohort is null)
        {
            return false;
        }

        cohort.Status = status;
        if (openedAtUtc is { } opened)
        {
            cohort.OpenedAtUtc = opened;
        }

        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> PrunePageAsync(string urlPath, PruneReason reason, DateTime nowUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(urlPath);

        var changedRows = await context.Set<PageIndexState>()
            .Where(page => page.UrlPath == urlPath && page.State == IndexState.Indexable && page.PrunedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(page => page.PrunedAtUtc, (DateTime?)nowUtc)
                    .SetProperty(page => page.PruneReason, (PruneReason?)reason)
                    .SetProperty(page => page.State, IndexState.NoIndex)
                    .SetProperty(page => page.ContentChangedAtUtc, nowUtc),
                cancellationToken);
        return changedRows > 0;
    }
}
