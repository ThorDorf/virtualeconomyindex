using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob;

/// <summary>
/// Every <c>Jobs:SitemapAssignmentJob:IntervalSeconds</c> (1800) gives every <c>Indexable</c> page a permanent sitemap file name and moves
/// the one "content modified" value of price pages at most once a day (task ING-042, decision SEO-5, search playbook sections 4.6 and
/// 4.7). Part one walks the pages without a name in order of identifier and fills the highest existing part of each section and
/// cohort up to <c>Sitemaps:MaximumUrlsPerFile</c>; a name is never changed or cleared. Part two sets <c>content_changed_at_utc</c> of
/// <c>Item</c>, <c>Variant</c> and <c>Container</c> pages to 00:00 of today when yesterday's daily close or marketplace count differs
/// from the day before. Both parts work in batches, check <see cref="JobStepContext.DeadlineUtc"/> between batches and resume from
/// <c>job_state</c>; every batch is idempotent. A step that named pages writes the <c>sitemap</c> cache tag with <c>purgesEdge</c> true.
/// </summary>
public sealed partial class SitemapAssignmentJob(
    ISitemapAssignmentStore store,
    IOptions<SitemapAssignmentJobOptions> options,
    ICacheInvalidationEventWriter cacheInvalidationEventWriter,
    TimeProvider timeProvider,
    ILogger<SitemapAssignmentJob> logger) : IBackgroundJob
{
    public string Name => nameof(SitemapAssignmentJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        var state = SitemapAssignmentJobState.Parse(context.SavedState);
        var allocator = new SitemapFileAllocator(settings.MaximumUrlsPerFile);
        var assigned = 0;
        var withoutGame = 0;
        var changed = 0;
        var batches = 0;

        if (state.Phase == SitemapAssignmentPhase.AssignNames)
        {
            while (true)
            {
                if (HasNoTimeLeft(context, batches))
                {
                    return await ContinueAsync(state, assigned, withoutGame, changed, cancellationToken).ConfigureAwait(false);
                }

                var pages = await store.ReadUnassignedPagesAsync(state.LastIdentifier, settings.AssignmentBatchSize, cancellationToken).ConfigureAwait(false);
                batches++;
                if (pages.Count == 0)
                {
                    state = new SitemapAssignmentJobState(SitemapAssignmentPhase.MarkPriceChanges, 0);
                    break;
                }

                var assignments = new List<SitemapAssignment>(pages.Count);
                foreach (var page in pages)
                {
                    var baseName = SitemapFileNamer.BaseName(page.PageType, page.GameSlug, page.ContentType, page.CohortNumber, settings);
                    if (baseName is null)
                    {
                        withoutGame++;
                        LogPageWithoutGame(logger, page.Identifier, page.PageType);
                        continue;
                    }

                    if (!allocator.IsLoaded(baseName))
                    {
                        allocator.Load(baseName, await store.ReadFileFillAsync(baseName, cancellationToken).ConfigureAwait(false));
                    }

                    assignments.Add(new SitemapAssignment(page.Identifier, allocator.Next(baseName)));
                }

                assigned += await store.AssignAsync(assignments, cancellationToken).ConfigureAwait(false);
                state = state with { LastIdentifier = pages[^1].Identifier };
            }
        }

        var todayStartUtc = DateTime.SpecifyKind(context.RunStartedAtUtc.Date, DateTimeKind.Utc);
        var yesterday = DateOnly.FromDateTime(todayStartUtc).AddDays(-1);
        var dayBefore = yesterday.AddDays(-1);
        while (true)
        {
            if (HasNoTimeLeft(context, batches))
            {
                return await ContinueAsync(state, assigned, withoutGame, changed, cancellationToken).ConfigureAwait(false);
            }

            var batch = await store.MarkPriceChangesAsync(state.LastIdentifier, settings.AssignmentBatchSize, yesterday, dayBefore, todayStartUtc, cancellationToken).ConfigureAwait(false);
            batches++;
            changed += batch.ChangedCount;
            if (batch.LastIdentifier is not { } lastIdentifier)
            {
                break;
            }

            state = state with { LastIdentifier = lastIdentifier };
        }

        await WriteSitemapTagAsync(assigned, cancellationToken).ConfigureAwait(false);
        var summary = string.Create(CultureInfo.InvariantCulture, $"Sitemap assignment: {assigned} pages named, {withoutGame} pages without a game left unnamed, {changed} pages with a new modified time; run complete");
        LogCompleted(logger, assigned, withoutGame, changed);
        return JobStepResult.Completed(assigned + changed, withoutGame, summary);
    }

    private bool HasNoTimeLeft(JobStepContext context, int batches) =>
        batches > 0 && timeProvider.GetUtcNow().UtcDateTime >= context.DeadlineUtc;

    private async Task<JobStepResult> ContinueAsync(SitemapAssignmentJobState state, int assigned, int withoutGame, int changed, CancellationToken cancellationToken)
    {
        await WriteSitemapTagAsync(assigned, cancellationToken).ConfigureAwait(false);
        var summary = string.Create(CultureInfo.InvariantCulture, $"Sitemap assignment: {assigned} pages named, {changed} pages with a new modified time; continuing with {state.Phase} after page {state.LastIdentifier}");
        LogStepEnded(logger, assigned, changed, state.Phase, state.LastIdentifier);
        return JobStepResult.Continue(state.Serialize(), assigned + changed, withoutGame, null, summary);
    }

    private async Task WriteSitemapTagAsync(int assigned, CancellationToken cancellationToken)
    {
        if (assigned > 0)
        {
            await cacheInvalidationEventWriter.WriteAsync([CacheTags.Sitemap], purgesEdge: true, cancellationToken).ConfigureAwait(false);
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Warning, Message = "Page {PageIdentifier} of type {PageType} has no game, so its section name cannot be completed; it gets no sitemap file name.")]
    private static partial void LogPageWithoutGame(ILogger logger, int pageIdentifier, VirtualEconomyIndex.Domain.Site.PageType pageType);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "Sitemap assignment finished: {AssignedCount} pages named, {WithoutGameCount} pages without a game left unnamed, {ChangedCount} pages with a new modified time.")]
    private static partial void LogCompleted(ILogger logger, int assignedCount, int withoutGameCount, int changedCount);

    [LoggerMessage(EventId = 3, Level = LogLevel.Information, Message = "Sitemap assignment step ended: {AssignedCount} pages named, {ChangedCount} pages with a new modified time; next {Phase} after page {LastIdentifier}.")]
    private static partial void LogStepEnded(ILogger logger, int assignedCount, int changedCount, SitemapAssignmentPhase phase, int lastIdentifier);
}
