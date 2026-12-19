using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Operations;
#pragma warning restore IDE0130

/// <summary>
/// Reads the dashboard in 5 statements: the cohorts, the newest check of each cohort, the newest link report, the crawler
/// hits and the indexable page counts. Not cached: the owner's dashboard always shows the current state.
/// </summary>
internal sealed class IndexationDashboardQuery(
    VirtualEconomyIndexDbContext context,
    TimeProvider timeProvider) : IIndexationDashboardQuery
{
    private const int ShortWindowDays = 7;
    private const int LongWindowDays = 30;
    private const int ShareDecimals = 4;

    public async Task<IndexationDashboardReadModel> GetAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var yesterday = DateOnly.FromDateTime(now).AddDays(-1);

        var cohorts = await ReadCohortsAsync(cancellationToken);
        var checks = await ReadNewestChecksAsync(cancellationToken);
        var linkGraphReport = await ReadNewestLinkGraphReportAsync(cancellationToken);
        var crawlerHits = await ReadCrawlerHitsAsync(yesterday, cancellationToken);
        var (indexablePageCount, crawledPageCount) = await ReadPageCountsAsync(now, cancellationToken);

        var cohortReadModels = cohorts
            .Select(cohort => new IndexationDashboardCohortReadModel(
                cohort.CohortNumber,
                cohort.SizeLimit,
                cohort.Status,
                cohort.OpenedAtUtc,
                cohort.PageCount,
                cohort.IndexedPageCount,
                cohort.IndexedShare,
                checks.GetValueOrDefault(cohort.Identifier)))
            .ToList();

        decimal? crawledShare = indexablePageCount == 0
            ? null
            : Math.Round((decimal)crawledPageCount / indexablePageCount, ShareDecimals, MidpointRounding.AwayFromZero);

        return new IndexationDashboardReadModel(
            cohortReadModels,
            linkGraphReport,
            crawlerHits,
            indexablePageCount,
            crawledPageCount,
            crawledShare);
    }

    private Task<List<CohortRow>> ReadCohortsAsync(CancellationToken cancellationToken)
    {
        // Statement 1: the few cohort rows, in the order of the unique index on cohort_number.
        return context.Set<ReleaseCohort>()
            .AsNoTracking()
            .OrderBy(cohort => cohort.CohortNumber)
            .Select(cohort => new CohortRow(
                cohort.Identifier,
                cohort.CohortNumber,
                cohort.SizeLimit,
                cohort.Status,
                cohort.OpenedAtUtc,
                cohort.PageCount,
                cohort.IndexedPageCount,
                cohort.IndexedShare))
            .ToListAsync(cancellationToken);
    }

    private async Task<Dictionary<short, IndexationDashboardCheckReadModel>> ReadNewestChecksAsync(CancellationToken cancellationToken)
    {
        // Statement 2: the newest check per cohort; the inner maximum is a lookup in
        // uq_indexation_checks_cohort_identifier_check_date.
        var checks = context.Set<IndexationCheck>().AsNoTracking();
        // The provider cannot read a DATE column into DateOnly, so the date travels as year, month and day.
        var rows = await checks
            .Where(check => check.CheckDate == checks
                .Where(other => other.CohortIdentifier == check.CohortIdentifier)
                .Max(other => other.CheckDate))
            .Select(check => new
            {
                check.Identifier,
                check.CreatedAtUtc,
                check.CohortIdentifier,
                check.SourceName,
                check.SubmittedPageCount,
                check.IndexedPageCount,
                check.CrawledNotIndexedPageCount,
                check.DiscoveredNotIndexedPageCount,
                check.IndexedShare,
                check.CrawledNotIndexedShare,
                check.SpotCheckPageCount,
                check.SpotCheckIndexedPageCount,
                check.CohortAgeDays,
                check.CrawlerErrorShare,
                check.MedianCrawlerResponseMilliseconds,
                check.PassesLinkGraphCheck,
                check.PassesCoreWebVitals,
                check.PassesSearchEngineUpdateCheck,
                check.PassesAllChecks,
                check.Decision,
                check.Note,
                CheckYear = check.CheckDate.Year,
                CheckMonth = check.CheckDate.Month,
                CheckDay = check.CheckDate.Day,
            })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(
            row => row.CohortIdentifier,
            row => new IndexationDashboardCheckReadModel(
                row.Identifier,
                row.CreatedAtUtc,
                row.CohortIdentifier,
                new DateOnly(row.CheckYear, row.CheckMonth, row.CheckDay),
                row.SourceName,
                row.SubmittedPageCount,
                row.IndexedPageCount,
                row.CrawledNotIndexedPageCount,
                row.DiscoveredNotIndexedPageCount,
                row.IndexedShare,
                row.CrawledNotIndexedShare,
                row.SpotCheckPageCount,
                row.SpotCheckIndexedPageCount,
                row.CohortAgeDays,
                row.CrawlerErrorShare,
                row.MedianCrawlerResponseMilliseconds,
                row.PassesLinkGraphCheck,
                row.PassesCoreWebVitals,
                row.PassesSearchEngineUpdateCheck,
                row.PassesAllChecks,
                row.Decision,
                row.Note));
    }

    private async Task<IndexationDashboardLinkGraphReportReadModel?> ReadNewestLinkGraphReportAsync(CancellationToken cancellationToken)
    {
        // Statement 3: the last row of the primary key.
        var report = await context.Set<LinkGraphReport>()
            .AsNoTracking()
            .OrderByDescending(row => row.ReportDate)
            .Select(row => new
            {
                ReportYear = row.ReportDate.Year,
                ReportMonth = row.ReportDate.Month,
                ReportDay = row.ReportDate.Day,
                row.CrawledPageCount,
                row.IndexablePageCount,
                row.PagesBelowMinimumInboundLinksCount,
                row.PagesBeyondMaximumClickDepthCount,
                row.LinksToHiddenPagesCount,
                row.LinksToRedirectsCount,
                row.LinksToMissingPagesCount,
                row.UnlinkedSitemapUrlCount,
                row.PassesCheck,
                row.CalculatedAtUtc,
            })
            .FirstOrDefaultAsync(cancellationToken);

        return report is null
            ? null
            : new IndexationDashboardLinkGraphReportReadModel(
                new DateOnly(report.ReportYear, report.ReportMonth, report.ReportDay),
                report.CrawledPageCount,
                report.IndexablePageCount,
                report.PagesBelowMinimumInboundLinksCount,
                report.PagesBeyondMaximumClickDepthCount,
                report.LinksToHiddenPagesCount,
                report.LinksToRedirectsCount,
                report.LinksToMissingPagesCount,
                report.UnlinkedSitemapUrlCount,
                report.PassesCheck,
                report.CalculatedAtUtc);
    }

    private async Task<List<IndexationDashboardCrawlerHitReadModel>> ReadCrawlerHitsAsync(DateOnly yesterday, CancellationToken cancellationToken)
    {
        // Statement 4: a range of the primary key on hit_date; the 7-day window sits inside the 30-day window.
        var shortWindowStart = yesterday.AddDays(1 - ShortWindowDays);
        var longWindowStart = yesterday.AddDays(1 - LongWindowDays);

        return await context.Set<CrawlerHitsDaily>()
            .AsNoTracking()
            .Where(hits => hits.HitDate >= longWindowStart && hits.HitDate <= yesterday)
            .GroupBy(hits => new { hits.CrawlerName, hits.StatusCode })
            .OrderBy(group => group.Key.CrawlerName)
            .ThenBy(group => group.Key.StatusCode)
            .Select(group => new IndexationDashboardCrawlerHitReadModel(
                group.Key.CrawlerName,
                group.Key.StatusCode,
                group.Sum(hits => hits.HitDate >= shortWindowStart ? hits.RequestCount : 0),
                group.Sum(hits => hits.RequestCount)))
            .ToListAsync(cancellationToken);
    }

    private async Task<(int IndexablePageCount, int CrawledPageCount)> ReadPageCountsAsync(DateTime now, CancellationToken cancellationToken)
    {
        // Statement 5: one scan of the Indexable range of ix_page_index_states_state_sitemap_file_name.
        var crawledSince = now.AddDays(-LongWindowDays);
        var counts = await context.Set<PageIndexState>()
            .AsNoTracking()
            .Where(state => state.State == IndexState.Indexable)
            .GroupBy(state => state.State)
            .Select(group => new
            {
                IndexablePageCount = group.Count(),
                CrawledPageCount = group.Count(state => state.LastCrawledAtUtc != null && state.LastCrawledAtUtc >= crawledSince),
            })
            .FirstOrDefaultAsync(cancellationToken);

        return counts is null ? (0, 0) : (counts.IndexablePageCount, counts.CrawledPageCount);
    }

    private sealed record CohortRow(
        short Identifier,
        short CohortNumber,
        int SizeLimit,
        ReleaseCohortStatus Status,
        DateTime? OpenedAtUtc,
        int PageCount,
        int IndexedPageCount,
        decimal IndexedShare);
}
