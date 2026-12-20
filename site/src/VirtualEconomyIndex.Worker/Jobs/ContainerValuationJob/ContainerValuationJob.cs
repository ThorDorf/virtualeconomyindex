using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;

/// <summary>
/// Every 15 minutes gives each case today's expected value, opening cost and return ratio in
/// <c>container_valuation_daily</c> (architecture section 4.2; product specification section 4.1; task ING-034). The prices are
/// the reference prices, else a daily close at most <c>ContainerValuation:MaximumCloseAgeDays</c> old; the odds are the stored
/// ones; the formulas are calls of the domain calculators (rule 10). A container without a reference price of its own, without
/// odds, or with too few priced outcomes gets no row today and is counted as skipped. The work is small and done in one step;
/// every write is an upsert, so a repeated step leaves the same rows, and a failure is thrown so the runner records
/// <c>Failed</c> and the next call retries.
/// </summary>
public sealed partial class ContainerValuationJob : IBackgroundJob
{
    private readonly IContainerValuationStore store;
    private readonly IOptions<ContainerValuationJobOptions> options;
    private readonly TimeProvider timeProvider;
    private readonly ILogger<ContainerValuationJob> logger;

    public ContainerValuationJob(
        IContainerValuationStore store,
        IOptions<ContainerValuationJobOptions> options,
        TimeProvider timeProvider,
        ILogger<ContainerValuationJob> logger)
    {
        this.store = store;
        this.options = options;
        this.timeProvider = timeProvider;
        this.logger = logger;
    }

    public string Name => nameof(ContainerValuationJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var calculatedAtUtc = new DateTime(now.Ticks - (now.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
        var today = DateOnly.FromDateTime(calculatedAtUtc);

        var input = await store.ReadAsync(today.AddDays(-settings.MaximumCloseAgeDays), cancellationToken).ConfigureAwait(false);
        var outcomes = new ContainerValuationBuilder(settings).Build(input, today, calculatedAtUtc);
        var rows = outcomes.Where(outcome => outcome.Row is not null).Select(outcome => outcome.Row!).ToList();
        var skippedCount = outcomes.Count - rows.Count;

        await store.UpsertAsync(rows, cancellationToken).ConfigureAwait(false);

        LogCompleted(logger, rows.Count, skippedCount);
        return JobStepResult.Completed(
            rows.Count,
            0,
            string.Create(CultureInfo.InvariantCulture, $"Valued {rows.Count} containers; skipped {skippedCount} for missing prices."));
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Container valuation run: {ValuedCount} containers valued, {SkippedCount} skipped for missing prices.")]
    private static partial void LogCompleted(ILogger logger, int valuedCount, int skippedCount);
}
