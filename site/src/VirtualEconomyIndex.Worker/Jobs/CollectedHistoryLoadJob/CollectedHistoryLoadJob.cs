using System.Globalization;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.CollectedHistoryLoadJob;

/// <summary>
/// Loads the price history that was collected before a release and travels with it as files (task ING-074, decision DATA-10), because
/// the sources give it one item at a time and the server would need days. Each batch is written to <c>source_price_daily</c>, exactly
/// as the import jobs do, and turned into the days of the graphs at once. Files are read in the order of their names, the best-known
/// items of a file first. A series the import jobs have stored already is passed, and they pass what this job has stored. A file whose
/// items are not in the catalogue yet waits. Without files the job does nothing.
/// </summary>
public sealed partial class CollectedHistoryLoadJob(
    CollectedHistoryStore store,
    ISourceHistoryWriter writer,
    HistoryBackcastCalculator calculator,
    IHostEnvironment hostEnvironment,
    IOptions<CollectedHistoryLoadJobOptions> options,
    TimeProvider timeProvider,
    ILogger<CollectedHistoryLoadJob> logger) : IBackgroundJob
{
    /// <summary>A stored series with fewer days than this share of the days in the file is written again.</summary>
    private const int StoredDaysPercent = 90;

    public string Name => nameof(CollectedHistoryLoadJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var directory = new DirectoryInfo(Path.GetFullPath(options.Value.Directory, hostEnvironment.ContentRootPath));
        var files = directory.Exists
            ? directory.GetFiles(CollectedHistoryFile.SearchPattern).OrderBy(file => file.Name, StringComparer.Ordinal).ToList()
            : [];
        if (files.Count == 0)
        {
            return JobStepResult.Completed(0, 0, "No collected history came with this release.");
        }

        var progress = CollectedHistoryProgress.Parse(await store.ReadProgressAsync(cancellationToken));
        progress.KeepOnly([.. files.Select(file => file.Name)]);
        var open = files.Where(file => IsDue(progress.For(file.Name, file.Length))).ToList();
        if (open.Count == 0 && !files.Any(file => IsDrawingDue(progress.For(file.Name, file.Length))))
        {
            return JobStepResult.Completed(0, 0, "Every file is loaded and drawn, or waits for its catalogue or prices.");
        }

        var recalculates = await calculator.IsRecalculationPendingAsync(cancellationToken);
        var loadedCount = 0;
        var failedCount = 0;
        foreach (var file in open)
        {
            try
            {
                loadedCount += await LoadFileAsync(file, progress, recalculates, context.DeadlineUtc, cancellationToken);
            }
            catch (Exception exception) when (exception is InvalidDataException or FormatException or OverflowException or ArgumentException or IOException)
            {
                // A damaged file, or one that is still being uploaded, does not hold up the files after it.
                failedCount++;
                progress.For(file.Name, file.Length).NextAttemptAtUtc = UtcNow().AddMinutes(options.Value.RetryMinutes);
                await store.WriteProgressAsync(progress.Serialise(), UtcNow(), cancellationToken);
                LogUnreadable(exception, file.Name);
            }

            if (UtcNow() >= context.DeadlineUtc)
            {
                break;
            }
        }

        var drawnCount = 0;
        foreach (var file in files)
        {
            if (UtcNow() >= context.DeadlineUtc)
            {
                break;
            }

            // A file counts attempts once it was read to its end, so it is readable.
            var fileProgress = progress.For(file.Name, file.Length);
            if (IsDrawingDue(fileProgress))
            {
                drawnCount += await DrawMissingGraphsAsync(file, fileProgress, progress, recalculates, context.DeadlineUtc, cancellationToken);
            }
        }

        var openCount = files.Count(file => IsDue(progress.For(file.Name, file.Length)) || IsDrawingDue(progress.For(file.Name, file.Length)));
        var summary = string.Create(CultureInfo.InvariantCulture, $"{loadedCount} series loaded, {drawnCount} missing graphs drawn, {openCount} of {files.Count} files left.");
        LogStep(Name, loadedCount, drawnCount, openCount);
        return openCount == 0
            ? JobStepResult.Completed(loadedCount + drawnCount, failedCount, summary)
            : JobStepResult.Continue(open.Count > 0 ? open[0].Name : files[0].Name, loadedCount + drawnCount, failedCount, openCount, summary);
    }

    private bool IsDue(CollectedHistoryFileProgress progress) => !progress.IsLoaded && !(progress.NextAttemptAtUtc > UtcNow());

    private bool IsDrawingDue(CollectedHistoryFileProgress progress) => progress.AttemptCount > 0 && !progress.IsDrawn && !(progress.NextDrawAtUtc > UtcNow());

    /// <summary>
    /// Draws the graphs of the series that were loaded before their item had a price of our own to be scaled to, as in a game that
    /// opens with the release. HistoryBackcastJob would come to them too, but it is one of the last jobs and needs hours for a new game.
    /// </summary>
    private async Task<int> DrawMissingGraphsAsync(
        FileInfo file, CollectedHistoryFileProgress fileProgress, CollectedHistoryProgress progress, bool recalculates, DateTime deadlineUtc, CancellationToken cancellationToken)
    {
        CollectedHistoryHeader header;
        using (var content = await CollectedHistoryFile.OpenAsync(file.FullName, cancellationToken))
        {
            header = content.Header;
        }

        var drawnCount = 0;
        while (UtcNow() < deadlineUtc)
        {
            var variants = await store.ReadVariantsWithoutGraphAsync(
                header.GameSlug, header.SourceName, fileProgress.DrawnVariantIdentifier, options.Value.GraphsPerBatch, cancellationToken);
            if (variants.Count > 0)
            {
                await calculator.CalculateAsync(variants, recalculates, cancellationToken);
                drawnCount += variants.Count;
                fileProgress.DrawnVariantIdentifier = variants[^1];
            }

            var isPassComplete = variants.Count < options.Value.GraphsPerBatch;
            if (isPassComplete)
            {
                // Prices of a new game arrive over some hours: the next pass takes the items that got theirs in the meantime.
                var waitingCount = await store.CountVariantsWithoutPriceAsync(header.GameSlug, header.SourceName, cancellationToken);
                fileProgress.DrawAttemptCount++;
                fileProgress.DrawnVariantIdentifier = 0;
                fileProgress.IsDrawn = fileProgress.DrawAttemptCount >= options.Value.MaximumAttempts
                    || waitingCount * 100 <= fileProgress.MatchedCount * (long)(100 - options.Value.MinimumMatchedPercent);
                fileProgress.NextDrawAtUtc = UtcNow().AddMinutes(options.Value.RetryMinutes);
            }

            await store.WriteProgressAsync(progress.Serialise(), UtcNow(), cancellationToken);
            if (isPassComplete)
            {
                break;
            }
        }

        return drawnCount;
    }

    /// <summary>Loads the file from where the last step stopped until its end or the deadline; returns the number of series written.</summary>
    private async Task<int> LoadFileAsync(FileInfo file, CollectedHistoryProgress progress, bool recalculates, DateTime deadlineUtc, CancellationToken cancellationToken)
    {
        var fileProgress = progress.For(file.Name, file.Length);
        var loadedCount = 0;
        using var content = await CollectedHistoryFile.OpenAsync(file.FullName, cancellationToken);
        await content.SkipAsync(fileProgress.ReadCount, cancellationToken);
        while (UtcNow() < deadlineUtc)
        {
            var items = await content.ReadAsync(options.Value.ItemsPerBatch, cancellationToken);
            var variants = await ReadVariantsAsync(content.Header, items, cancellationToken);
            loadedCount += await LoadBatchAsync(content.Header, items, variants, recalculates, cancellationToken);
            fileProgress.ReadCount += items.Count;
            fileProgress.MatchedCount += variants.Count;

            // The first items are the best known. Without any of them the catalogue of the game is not there yet.
            if (items.Count < options.Value.ItemsPerBatch || fileProgress.MatchedCount == 0)
            {
                EndReading(file.Name, fileProgress);
                await store.WriteProgressAsync(progress.Serialise(), UtcNow(), cancellationToken);
                break;
            }

            await store.WriteProgressAsync(progress.Serialise(), UtcNow(), cancellationToken);
        }

        return loadedCount;
    }

    private void EndReading(string fileName, CollectedHistoryFileProgress progress)
    {
        if (progress.MatchedCount > 0)
        {
            progress.AttemptCount++;
            progress.IsLoaded = progress.AttemptCount >= options.Value.MaximumAttempts
                || progress.MatchedCount * 100L >= progress.ReadCount * (long)options.Value.MinimumMatchedPercent;
        }

        LogFileRead(fileName, progress.MatchedCount, progress.ReadCount, progress.IsLoaded);
        if (!progress.IsLoaded)
        {
            progress.NextAttemptAtUtc = UtcNow().AddMinutes(options.Value.RetryMinutes);
            progress.ReadCount = 0;
            progress.MatchedCount = 0;
        }
    }

    private async Task<IReadOnlyDictionary<string, long>> ReadVariantsAsync(CollectedHistoryHeader header, IReadOnlyList<CollectedSeries> items, CancellationToken cancellationToken)
    {
        List<string> keys = [.. items.Select(item => item.Key)];
        return header.MarketplaceSlug is { } marketplaceSlug
            ? await store.ReadMappedVariantsAsync(marketplaceSlug, keys, cancellationToken)
            : await writer.GetVariantIdentifiersAsync(header.GameSlug, keys, cancellationToken);
    }

    private async Task<int> LoadBatchAsync(
        CollectedHistoryHeader header,
        IReadOnlyList<CollectedSeries> items,
        IReadOnlyDictionary<string, long> variants,
        bool recalculates,
        CancellationToken cancellationToken)
    {
        var stored = await store.ReadStoredSeriesAsync(header.SourceName, [.. variants.Values.Select(variant => checked((int)variant))], cancellationToken);
        var importedAtUtc = WholeSeconds(UtcNow());
        var rows = new List<SourcePriceDaily>();
        var written = new List<int>();
        foreach (var item in items)
        {
            if (item.Points.Count == 0 || !variants.TryGetValue(item.Key, out var found))
            {
                continue;
            }

            var variant = checked((int)found);
            if (stored.TryGetValue(variant, out var series)
                && series.FirstDay <= item.Points[0].Day
                && series.LastDay >= item.Points[^1].Day
                && series.DayCount * 100 >= item.Points.Count * (long)StoredDaysPercent)
            {
                continue;
            }

            written.Add(variant);
            rows.AddRange(item.Points.Select(point => new SourcePriceDaily
            {
                VariantIdentifier = variant,
                SourceName = header.SourceName,
                PriceDate = point.Day,
                PriceKind = header.PriceKind,
                PriceAmount = point.Price,
                CurrencyCode = header.CurrencyCode,
                Volume = point.Volume,
                ImportedAtUtc = importedAtUtc,
            }));
        }

        await writer.UpsertDailyAsync(rows, cancellationToken);
        await calculator.CalculateAsync(written, recalculates, cancellationToken);
        return written.Count;
    }

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;

    private static DateTime WholeSeconds(DateTime value) => new(value.Ticks - (value.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: {LoadedCount} series loaded, {DrawnCount} missing graphs drawn, {OpenCount} files left.")]
    private partial void LogStep(string jobName, int loadedCount, int drawnCount, int openCount);

    [LoggerMessage(Level = LogLevel.Error, Message = "Collected history {FileName} could not be read; it is tried again later.")]
    private partial void LogUnreadable(Exception exception, string fileName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Collected history {FileName}: {MatchedCount} of {ReadCount} items are in the catalogue, loaded: {IsLoaded}.")]
    private partial void LogFileRead(string fileName, int matchedCount, int readCount, bool isLoaded);
}
