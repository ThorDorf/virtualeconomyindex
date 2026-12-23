using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.CacheInvalidation;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>
/// Creates and keeps current the Counter-Strike 2 catalogue from <see cref="ICounterStrike2CatalogueSource"/>
/// (architecture section 4.2, row <c>CatalogueImportJob</c>; task ING-020). Runs the shrink guard, then every
/// registered <see cref="ICatalogueImportStep"/> in <see cref="ICatalogueImportStep.Order"/>. A run longer than one
/// <c>/jobs/run</c> call saves its position (<see cref="CatalogueImportJobState"/>) and continues at the next call.
/// Never deletes a row and never changes a slug.
/// </summary>
public sealed partial class CatalogueImportJob(
    VirtualEconomyIndexDbContext database,
    ICounterStrike2CatalogueSource source,
    IEnumerable<ICatalogueImportStep> steps,
    CatalogueSnapshotCache snapshotCache,
    ICacheInvalidationEventWriter cacheInvalidationEventWriter,
    IOptions<CatalogueImportJobOptions> options,
    IOptions<ByMykelCatalogueOptions> catalogueSourceOptions,
    TimeProvider timeProvider,
    ILogger<CatalogueImportJob> logger) : IBackgroundJob
{
    public string Name => nameof(CatalogueImportJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var gameIdentifier = await ReadGameIdentifierAsync(cancellationToken);
        var state = CatalogueImportJobState.Deserialize(context.SavedState);
        var snapshot = state is null ? null : snapshotCache.Get(state.ContentHash);
        if (snapshot is null)
        {
            snapshot = await source.GetSnapshotAsync(cancellationToken);
            snapshotCache.Set(snapshot);
        }

        if (state is not null && !string.Equals(state.ContentHash, snapshot.ContentHash, StringComparison.Ordinal))
        {
            LogSnapshotChanged(Name);
            state = null;
        }

        if (state is null)
        {
            var wasEmpty = !await database.Set<Item>().AnyAsync(item => item.GameIdentifier == gameIdentifier, cancellationToken);
            await GuardAgainstShrinkAsync(snapshot, gameIdentifier, cancellationToken);
            state = new CatalogueImportJobState(snapshot.ContentHash, wasEmpty, int.MinValue, 0, false, []);
        }

        var orderedSteps = steps.OrderBy(step => step.Order).Where(step => step.Order >= state.NextStepOrder).ToList();
        var stepsRun = 0;
        foreach (var step in orderedSteps)
        {
            if (stepsRun > 0 && timeProvider.GetUtcNow().UtcDateTime >= context.DeadlineUtc)
            {
                return Continue(state with { NextStepOrder = step.Order, NextBatchIndex = 0 });
            }

            var firstBatchIndex = step.Order == state.NextStepOrder ? state.NextBatchIndex : 0;
            var importContext = new CatalogueImportContext(gameIdentifier, state.WasCatalogueEmptyAtStart, timeProvider.GetUtcNow().UtcDateTime)
            {
                FirstBatchIndex = firstBatchIndex,
                DeadlineUtc = context.DeadlineUtc,
            };
            var counts = await step.ExecuteAsync(snapshot, importContext, cancellationToken);
            state = state.Add(counts);
            stepsRun++;

            if (counts.NextBatchIndex is { } nextBatchIndex)
            {
                return Continue(state with { NextStepOrder = step.Order, NextBatchIndex = nextBatchIndex });
            }

            state = state with { NextStepOrder = step.Order + 1, NextBatchIndex = 0 };
        }

        if (state.AnyRowAdded)
        {
            await cacheInvalidationEventWriter.WriteAsync([CacheTags.Catalogue(gameIdentifier)], purgesEdge: true, cancellationToken);
        }

        snapshotCache.Clear();
        GiveMemoryBack();
        foreach (var counts in state.Counts)
        {
            LogCounts(Name, counts.TableName, counts.Added, counts.Changed, counts.Unchanged);
        }

        return JobStepResult.Completed(
            state.Counts.Sum(counts => counts.Added + counts.Changed),
            0,
            Summarise(state, snapshot));
    }

    /// <summary>
    /// Throws <see cref="CatalogueShrinkException"/> when the snapshot has more than
    /// <c>Connectors:ByMykelCatalogue:MaximumShrinkPercent</c> percent fewer skins than the game has items of the classes
    /// <c>WeaponSkin</c>, <c>Knife</c> and <c>Gloves</c>.
    /// </summary>
    private async Task GuardAgainstShrinkAsync(CounterStrike2CatalogueSnapshot snapshot, short gameIdentifier, CancellationToken cancellationToken)
    {
        var skinClassKeys = CatalogueImportPlanBuilder.SkinClassKeys.ToList();
        var storedSkinCount = await database.Set<Item>()
            .AsNoTracking()
            .CountAsync(
                item => item.GameIdentifier == gameIdentifier && item.ItemClass != null && skinClassKeys.Contains(item.ItemClass.ClassKey),
                cancellationToken);
        var snapshotSkinCount = snapshot.Skins.Count;
        var maximumShrinkPercent = catalogueSourceOptions.Value.MaximumShrinkPercent;
        if (IsShrinkTooLarge(storedSkinCount, snapshotSkinCount, maximumShrinkPercent))
        {
            throw new CatalogueShrinkException(string.Create(
                CultureInfo.InvariantCulture,
                $"The catalogue snapshot has {snapshotSkinCount} skins and the catalogue {storedSkinCount}: more than {maximumShrinkPercent} percent fewer. Nothing was written."));
        }
    }

    /// <summary>True when <paramref name="snapshotCount"/> is more than <paramref name="maximumShrinkPercent"/> percent below <paramref name="storedCount"/>.</summary>
    public static bool IsShrinkTooLarge(int storedCount, int snapshotCount, int maximumShrinkPercent) =>
        storedCount > 0 && (long)(storedCount - snapshotCount) * 100 > (long)maximumShrinkPercent * storedCount;

    private async Task<short> ReadGameIdentifierAsync(CancellationToken cancellationToken)
    {
        var gameSlug = options.Value.GameSlug;
        var identifiers = await database.Set<Game>()
            .AsNoTracking()
            .Where(game => game.Slug == gameSlug)
            .Select(game => game.Identifier)
            .ToListAsync(cancellationToken);
        return identifiers.Count == 1
            ? identifiers[0]
            : throw new CatalogueImportException($"No games row has the slug '{gameSlug}' (CatalogueImport:GameSlug).");
    }

    /// <summary>
    /// The import needs hundreds of megabytes for the downloaded files and then nothing; without this the process keeps them,
    /// because a quiet site rarely collects. The host has 1 GB for everything (decision HOST-1).
    /// </summary>
    private static void GiveMemoryBack() =>
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);

    private JobStepResult Continue(CatalogueImportJobState state)
    {
        var processed = state.Counts.Sum(counts => counts.Added + counts.Changed);
        LogContinued(Name, state.NextStepOrder, state.NextBatchIndex);
        return JobStepResult.Continue(
            state.Serialize(),
            processed,
            0,
            null,
            string.Create(CultureInfo.InvariantCulture, $"Continues at step {state.NextStepOrder}, batch {state.NextBatchIndex}; {FormatCounts(state)}"));
    }

    private static string Summarise(CatalogueImportJobState state, CounterStrike2CatalogueSnapshot snapshot) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"Snapshot {snapshot.ContentHash}{(snapshot.IsLastGoodCopy ? " (last good copy)" : string.Empty)}; {FormatCounts(state)}");

    private static string FormatCounts(CatalogueImportJobState state) =>
        state.Counts.Count == 0
            ? "nothing imported"
            : string.Join(
                "; ",
                state.Counts.Select(counts => string.Create(
                    CultureInfo.InvariantCulture,
                    $"{counts.TableName}: {counts.Added} added, {counts.Changed} changed, {counts.Unchanged} unchanged")));

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: {TableName} {Added} added, {Changed} changed, {Unchanged} unchanged.")]
    private partial void LogCounts(string jobName, string tableName, int added, int changed, int unchanged);

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: stopped at the call budget; continues at step {StepOrder}, batch {BatchIndex}.")]
    private partial void LogContinued(string jobName, int stepOrder, int batchIndex);

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: the catalogue snapshot changed since the saved state; the import starts again.")]
    private partial void LogSnapshotChanged(string jobName);
}
