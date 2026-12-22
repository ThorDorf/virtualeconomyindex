using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;

/// <summary>
/// Each night (<c>Jobs:LinkGraphJob:DailyAtUtc</c>) crawls our own rendered pages and stores the internal link graph, the inbound link
/// count and click depth of every page, and the orphan report (task ING-052, search playbook section 6.6). The crawl takes many
/// steps (TECH-4): the position is the saved state (<see cref="LinkGraphJobState"/>), the links found wait in
/// <c>internal_link_candidates</c>, and nothing is visible until the crawl is done. Then one transaction writes the measures and the
/// report, which the indexation gate reads, and <c>internal_links</c>, which only the owner's dashboard reads, follows in batches: as
/// one transaction it takes longer than a step once there are tens of thousands of pages. When more than
/// <c>LinkGraph:MaximumFailedRequestPercent</c> of the crawl set fails, the job throws and the previous graph stays.
/// </summary>
public sealed partial class LinkGraphJob(
    LinkGraphCrawler crawler,
    LinkGraphStore store,
    IOptions<LinkGraphJobOptions> options,
    TimeProvider timeProvider,
    ILogger<LinkGraphJob> logger) : IBackgroundJob
{
    private static readonly IReadOnlyDictionary<string, int> NoLinks = new Dictionary<string, int>();

    public string Name => nameof(LinkGraphJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var state = LinkGraphJobState.Parse(context.SavedState) ?? new LinkGraphJobState { RunIdentifier = context.JobRunIdentifier };
        var crawledBefore = state.CrawledPageCount;
        var failedBefore = state.FailedRequestCount;
        var step = new CrawlStep(context.DeadlineUtc);

        switch (state.Phase)
        {
            // Each of these gets a step of its own, so that what it needs is saved before it starts.
            case LinkGraphPhase.Publish:
                await PublishAsync(state, step, context, cancellationToken).ConfigureAwait(false);
                break;
            case LinkGraphPhase.Links:
                await ReplaceLinksAsync(state, cancellationToken).ConfigureAwait(false);
                break;
            case LinkGraphPhase.Cleanup:
                if (await store.DeleteAllCandidatesAsync(() => HasTimeLeft(step), cancellationToken).ConfigureAwait(false))
                {
                    return JobStepResult.Completed(
                        state.CrawledPageCount,
                        state.FailedRequestCount,
                        state.ReportSummary ?? string.Empty);
                }

                break;
            default:
                if ((state.Phase != LinkGraphPhase.Start || await StartAsync(state, step, cancellationToken).ConfigureAwait(false))
                    && (state.Phase != LinkGraphPhase.Pages || await CrawlPagesAsync(state, step, cancellationToken).ConfigureAwait(false))
                    && (state.Phase != LinkGraphPhase.SitemapPages || await CrawlSitemapPagesAsync(state, step, cancellationToken).ConfigureAwait(false)))
                {
                    await RequestTargetsAsync(state, step, cancellationToken).ConfigureAwait(false);
                }

                break;
        }

        return JobStepResult.Continue(
            state.Serialize(),
            state.CrawledPageCount - crawledBefore,
            state.FailedRequestCount - failedBefore,
            Math.Max(0, state.CrawlSetSize - state.CrawledPageCount),
            string.Create(CultureInfo.InvariantCulture, $"Link graph: {state.CrawledPageCount} of {state.CrawlSetSize} pages crawled, {state.FailedRequestCount} requests failed; continues with {state.Phase}"));
    }

    private async Task<bool> StartAsync(LinkGraphJobState state, CrawlStep step, CancellationToken cancellationToken)
    {
        if (!await store.DeleteAllCandidatesAsync(() => HasTimeLeft(step), cancellationToken).ConfigureAwait(false))
        {
            return false;
        }

        var sitemapPaths = await ReadSitemapAsync(step, cancellationToken).ConfigureAwait(false);
        if (sitemapPaths is null)
        {
            return false;
        }

        var pages = await store.ReadAllPagesAsync(cancellationToken).ConfigureAwait(false);
        var servedCount = pages.Count(page => page.State != IndexState.Hidden);
        state.CrawlSetSize = servedCount + SitemapPagesToCrawl(sitemapPaths, pages).Count;
        state.Phase = LinkGraphPhase.Pages;
        return true;
    }

    private async Task<bool> CrawlPagesAsync(LinkGraphJobState state, CrawlStep step, CancellationToken cancellationToken)
    {
        while (true)
        {
            var pages = await store.ReadServedPagesAsync(state.LastPageIdentifier, options.Value.CrawlBatchSize, cancellationToken).ConfigureAwait(false);
            if (pages.Count == 0)
            {
                state.Phase = LinkGraphPhase.SitemapPages;
                return true;
            }

            var crawled = new List<CrawledPageLinks>(pages.Count);
            var paused = false;
            foreach (var page in pages)
            {
                var response = await RequestAsync(page.UrlPath, step, cancellationToken).ConfigureAwait(false);
                if (response is null)
                {
                    paused = true;
                    break;
                }

                crawled.Add(new CrawledPageLinks(page.Identifier, null, Record(state, page.UrlPath, response)));
                state.LastPageIdentifier = page.Identifier;
            }

            await store.WriteCandidatesAsync(state.RunIdentifier, crawled, cancellationToken).ConfigureAwait(false);
            if (paused)
            {
                return false;
            }
        }
    }

    private async Task<bool> CrawlSitemapPagesAsync(LinkGraphJobState state, CrawlStep step, CancellationToken cancellationToken)
    {
        var sitemapPaths = await ReadSitemapAsync(step, cancellationToken).ConfigureAwait(false);
        if (sitemapPaths is null)
        {
            return false;
        }

        var pages = await store.ReadAllPagesAsync(cancellationToken).ConfigureAwait(false);
        var identifiers = pages.ToDictionary(page => page.UrlPath, page => page.Identifier, StringComparer.Ordinal);
        var remaining = SitemapPagesToCrawl(sitemapPaths, pages).Where(path => string.CompareOrdinal(path, state.LastPath) > 0);
        foreach (var batch in remaining.Chunk(options.Value.CrawlBatchSize))
        {
            var crawled = new List<CrawledPageLinks>(batch.Length);
            var paused = false;
            foreach (var path in batch)
            {
                var response = await RequestAsync(path, step, cancellationToken).ConfigureAwait(false);
                if (response is null)
                {
                    paused = true;
                    break;
                }

                var links = Record(state, path, response);
                if (identifiers.TryGetValue(path, out var identifier))
                {
                    crawled.Add(new CrawledPageLinks(identifier, null, links));
                }
                else if (response.IsAvailable)
                {
                    state.PagesWithoutRowCount++;
                    crawled.Add(new CrawledPageLinks(-state.PagesWithoutRowCount, path, links));
                }

                state.LastPath = path;
            }

            await store.WriteCandidatesAsync(state.RunIdentifier, crawled, cancellationToken).ConfigureAwait(false);
            if (paused)
            {
                return false;
            }
        }

        state.Phase = LinkGraphPhase.Targets;
        state.LastPath = string.Empty;
        return true;
    }

    private async Task RequestTargetsAsync(LinkGraphJobState state, CrawlStep step, CancellationToken cancellationToken)
    {
        // The query reads every link found, so a step reads the unknown targets once and the next step goes on where this one ends.
        var limit = options.Value.WriteBatchSize;
        var paths = await store.ReadUnknownTargetsAsync(state.RunIdentifier, state.LastPath, limit, cancellationToken).ConfigureAwait(false);
        var available = new List<CrawledPageLinks>();
        var paused = false;
        foreach (var path in paths)
        {
            var response = await RequestAsync(path, step, cancellationToken).ConfigureAwait(false);
            if (response is null)
            {
                paused = true;
                break;
            }

            if (response.IsAvailable)
            {
                state.PagesWithoutRowCount++;
                available.Add(new CrawledPageLinks(-state.PagesWithoutRowCount, path, NoLinks));
            }

            state.LastPath = path;
        }

        await store.WriteCandidatesAsync(state.RunIdentifier, available, cancellationToken).ConfigureAwait(false);
        if (!paused && paths.Count < limit)
        {
            state.Phase = LinkGraphPhase.Publish;
        }
    }

    /// <summary>Changes nothing when the sitemap cannot be read yet; the next step tries again.</summary>
    private async Task PublishAsync(LinkGraphJobState state, CrawlStep step, JobStepContext context, CancellationToken cancellationToken)
    {
        var sitemapPaths = await ReadSitemapAsync(step, cancellationToken).ConfigureAwait(false);
        if (sitemapPaths is null)
        {
            return;
        }

        var settings = options.Value;
        var pages = await store.ReadAllPagesAsync(cancellationToken).ConfigureAwait(false);
        var builder = new LinkGraphBuilder(
            pages,
            await store.ReadRedirectPathsAsync(cancellationToken).ConfigureAwait(false),
            await store.ReadPagesWithoutRowAsync(state.RunIdentifier, cancellationToken).ConfigureAwait(false));
        await store.AddLinksAsync(state.RunIdentifier, builder, cancellationToken).ConfigureAwait(false);
        var result = builder.Build(
            DateOnly.FromDateTime(context.RunStartedAtUtc),
            timeProvider.GetUtcNow().UtcDateTime,
            state.CrawledPageCount,
            sitemapPaths,
            settings.MinimumInboundLinks,
            settings.MaximumClickDepth);
        await store.PublishAsync(result, cancellationToken).ConfigureAwait(false);
        var report = result.Report;
        state.ReportSummary = string.Create(
            CultureInfo.InvariantCulture,
            $"Link graph: {report.CrawledPageCount} pages crawled, {result.LinkCount} links; {report.IndexablePageCount} indexable pages, {report.PagesBelowMinimumInboundLinksCount} below minimum inbound links, {report.PagesBeyondMaximumClickDepthCount} beyond maximum click depth; links to hidden pages {report.LinksToHiddenPagesCount}, redirects {report.LinksToRedirectsCount}, missing pages {report.LinksToMissingPagesCount}; {report.UnlinkedSitemapUrlCount} unlinked sitemap URLs");
        state.Phase = LinkGraphPhase.Links;
        state.LastPageIdentifier = 0;

        LogPublished(
            logger,
            report.PassesCheck ? LogLevel.Information : LogLevel.Warning,
            report.CrawledPageCount,
            result.LinkCount,
            report.IndexablePageCount,
            report.PagesBelowMinimumInboundLinksCount,
            report.PagesBeyondMaximumClickDepthCount,
            report.LinksToHiddenPagesCount,
            report.LinksToRedirectsCount,
            report.LinksToMissingPagesCount,
            report.UnlinkedSitemapUrlCount);
    }

    /// <summary>One batch per step: a step that is cut off then repeats that batch only, however slow the database is.</summary>
    private async Task ReplaceLinksAsync(LinkGraphJobState state, CancellationToken cancellationToken)
    {
        var pages = await store.ReadAllPagesAsync(cancellationToken).ConfigureAwait(false);
        var batch = pages.Where(page => page.Identifier > state.LastPageIdentifier).Take(options.Value.WriteBatchSize).ToList();
        if (batch.Count == 0)
        {
            state.Phase = LinkGraphPhase.Cleanup;
            return;
        }

        await store.ReplaceLinksAsync(state.RunIdentifier, batch, cancellationToken).ConfigureAwait(false);
        state.LastPageIdentifier = batch[^1].Identifier;
    }

    private bool HasTimeLeft(CrawlStep step) => timeProvider.GetUtcNow().UtcDateTime < step.DeadlineUtc;

    /// <summary>
    /// The sitemap URLs that the rows in <c>Indexable</c> or <c>NoIndex</c> do not cover, in ordinal order, and the home page, where
    /// click depth starts, when it has no such row.
    /// </summary>
    private static List<string> SitemapPagesToCrawl(IReadOnlySet<string> sitemapPaths, IReadOnlyList<LinkGraphPage> pages)
    {
        var served = pages.Where(page => page.State != IndexState.Hidden).Select(page => page.UrlPath).ToHashSet(StringComparer.Ordinal);
        return [.. sitemapPaths.Append(LinkGraphBuilder.HomePath).Distinct(StringComparer.Ordinal).Where(path => !served.Contains(path)).Order(StringComparer.Ordinal)];
    }

    /// <summary>Counts one answer of the crawl set and returns the links of the page; throws when too many requests have failed.</summary>
    private IReadOnlyDictionary<string, int> Record(LinkGraphJobState state, string path, CrawlResponse response)
    {
        if (response.Outcome == CrawlOutcome.Failed)
        {
            state.FailedRequestCount++;
            LogRequestFailed(logger, path, (int?)response.StatusCode);
            if (state.FailedRequestCount * 100L > (long)options.Value.MaximumFailedRequestPercent * state.CrawlSetSize)
            {
                throw new InvalidOperationException(string.Create(
                    CultureInfo.InvariantCulture,
                    $"The link graph crawl stopped: {state.FailedRequestCount} requests of a crawl set of {state.CrawlSetSize} pages failed, more than {options.Value.MaximumFailedRequestPercent} percent. The previous graph is kept."));
            }
        }

        if (!response.IsAvailable)
        {
            return NoLinks;
        }

        state.CrawledPageCount++;
        return response.IsHtml ? AnchorExtractor.Extract(response.Body!, path, options.Value.PublicHost) : NoLinks;
    }

    /// <summary>
    /// One request, or null when the step must end: its time is used, or the site answered 429. The first request of a step is made
    /// whatever the time, so every step makes progress; when that one is answered 429 the step waits as long as the site asks, so
    /// steps that follow each other without a pause do not press on.
    /// </summary>
    private async Task<CrawlResponse?> RequestAsync(string path, CrawlStep step, CancellationToken cancellationToken)
    {
        if (step.HasProgress && !HasTimeLeft(step))
        {
            return null;
        }

        var response = await crawler.GetAsync(path, step.HasProgress ? step.DeadlineUtc : null, cancellationToken).ConfigureAwait(false);
        if (response.Outcome != CrawlOutcome.Deferred)
        {
            step.HasProgress = true;
            return response;
        }

        await WaitAfterDeferralAsync(response, step, cancellationToken).ConfigureAwait(false);
        return null;
    }

    private async Task<IReadOnlySet<string>?> ReadSitemapAsync(CrawlStep step, CancellationToken cancellationToken)
    {
        if (step.SitemapPaths is null)
        {
            var sitemap = await crawler.ReadSitemapAsync(cancellationToken).ConfigureAwait(false);
            if (sitemap.Deferred is { } deferred)
            {
                await WaitAfterDeferralAsync(deferred, step, cancellationToken).ConfigureAwait(false);
                return null;
            }

            step.SitemapPaths = sitemap.Paths;
        }

        return step.SitemapPaths;
    }

    private async Task WaitAfterDeferralAsync(CrawlResponse response, CrawlStep step, CancellationToken cancellationToken)
    {
        if (response.StatusCode is null)
        {
            return;
        }

        LogRateLimited(logger, response.RetryAfter);
        var remaining = step.DeadlineUtc - timeProvider.GetUtcNow().UtcDateTime;
        if (step.HasProgress || remaining <= TimeSpan.Zero)
        {
            return;
        }

        var wait = response.RetryAfter is { } retryAfter && retryAfter < remaining ? retryAfter : remaining;
        await Task.Delay(wait, timeProvider, cancellationToken).ConfigureAwait(false);
    }

    [LoggerMessage(EventId = 1, Message = "Link graph: {CrawledPageCount} pages crawled, {LinkCount} links found, {IndexablePageCount} indexable pages; {BelowMinimumCount} below the minimum inbound links, {BeyondMaximumCount} beyond the maximum click depth, {HiddenCount} links to hidden pages, {RedirectCount} links to redirects, {MissingCount} links to missing pages, {UnlinkedCount} sitemap URLs without a link.")]
    private static partial void LogPublished(
        ILogger logger,
        LogLevel level,
        int crawledPageCount,
        int linkCount,
        int indexablePageCount,
        int belowMinimumCount,
        int beyondMaximumCount,
        int hiddenCount,
        int redirectCount,
        int missingCount,
        int unlinkedCount);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "Link graph: the request for {Path} failed with status {StatusCode}.")]
    private static partial void LogRequestFailed(ILogger logger, string path, int? statusCode);

    [LoggerMessage(EventId = 3, Level = LogLevel.Information, Message = "Link graph: the site answered 429 (retry after {RetryAfter}); the crawl continues in a later step.")]
    private static partial void LogRateLimited(ILogger logger, TimeSpan? retryAfter);

    /// <summary>What one step has done so far.</summary>
    private sealed class CrawlStep(DateTime deadlineUtc)
    {
        public DateTime DeadlineUtc { get; } = deadlineUtc;

        public bool HasProgress { get; set; }

        public IReadOnlySet<string>? SitemapPaths { get; set; }
    }
}
