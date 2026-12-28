using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Writers;

namespace VirtualEconomyIndex.Worker.Jobs.HourlyRollupJob;

/// <summary>
/// Recomputes the hourly rollups of a range of hour buckets by calling <see cref="IHourlyRollupWriter"/> for each range of variants
/// of a bucket (architecture section 4.2, <c>HourlyRollupJob</c>). It is used by the job and by the replay command (ING-047), and
/// never touches <c>reference_price_hourly</c>: past buckets of that table cannot be rebuilt.
/// </summary>
public sealed partial class HourlyRollupRecomputer(
    IHourlyRollupWriter hourlyRollupWriter,
    IOptions<HourlyRollupOptions> options,
    TimeProvider timeProvider,
    ILogger<HourlyRollupRecomputer> logger)
{
    /// <summary>
    /// Recomputes every hour bucket from <paramref name="fromHourUtc"/> to <paramref name="toHourUtc"/>, both included.
    /// Both must be whole hours in Coordinated Universal Time. A range whose end is before its start has no buckets.
    /// </summary>
    /// <returns>The sum of the row counts MySQL reported for the buckets.</returns>
    public async Task<int> RecomputeAsync(DateTime fromHourUtc, DateTime toHourUtc, CancellationToken cancellationToken)
    {
        var result = await RecomputeUntilAsync(fromHourUtc, toHourUtc, 1, null, cancellationToken).ConfigureAwait(false);
        return result.RowCount;
    }

    /// <summary>
    /// Like <see cref="RecomputeAsync"/>, but stops before the next range of variants once <paramref name="deadlineUtc"/> has passed.
    /// At least one range is recomputed per call, so repeated calls always make progress. The first bucket starts at
    /// <paramref name="firstVariant"/>, the others at the first variant.
    /// </summary>
    public async Task<HourlyRollupRecomputeResult> RecomputeUntilAsync(
        DateTime fromHourUtc,
        DateTime toHourUtc,
        int firstVariant,
        DateTime? deadlineUtc,
        CancellationToken cancellationToken)
    {
        RequireWholeHour(fromHourUtc, nameof(fromHourUtc));
        RequireWholeHour(toHourUtc, nameof(toHourUtc));

        var bucketCount = 0;
        var rowCount = 0;
        var hour = fromHourUtc;
        var variant = firstVariant;
        var variantsPerStatement = options.Value.VariantsPerStatement;
        var lastVariant = await hourlyRollupWriter.ReadLastVariantAsync(cancellationToken).ConfigureAwait(false);
        var isFirstRange = true;
        while (hour <= toHourUtc)
        {
            if (!isFirstRange && deadlineUtc is { } deadline && timeProvider.GetUtcNow().UtcDateTime >= deadline)
            {
                break;
            }

            rowCount += await hourlyRollupWriter
                .RollUpAsync(hour, hour.AddHours(1), variant, variant + variantsPerStatement - 1, cancellationToken)
                .ConfigureAwait(false);
            isFirstRange = false;
            variant += variantsPerStatement;
            if (variant > lastVariant)
            {
                bucketCount++;
                hour = hour.AddHours(1);
                variant = 1;
            }
        }

        var isComplete = hour > toHourUtc;
        LogRecomputed(logger, fromHourUtc, toHourUtc, bucketCount, rowCount, isComplete);
        return new HourlyRollupRecomputeResult(bucketCount, rowCount, hour, variant, isComplete);
    }

    private static void RequireWholeHour(DateTime value, string parameterName)
    {
        if (value.Kind == DateTimeKind.Local)
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "The time must be in Coordinated Universal Time.");
        }

        if (value.Ticks % TimeSpan.TicksPerHour != 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "The time must be a whole hour.");
        }
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Hourly rollup recomputed {BucketCount} buckets of {FromHourUtc:u} to {ToHourUtc:u}: {RowCount} rows affected; complete: {IsComplete}.")]
    private static partial void LogRecomputed(
        ILogger logger,
        DateTime fromHourUtc,
        DateTime toHourUtc,
        int bucketCount,
        int rowCount,
        bool isComplete);
}
