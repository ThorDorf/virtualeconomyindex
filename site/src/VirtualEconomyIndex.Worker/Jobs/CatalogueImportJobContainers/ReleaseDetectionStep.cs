using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJobContainers;

/// <summary>
/// Step 700: records every container and collection that steps 500 and 600 inserted in this call as a
/// <c>game_updates</c> row (<c>CatalogueImport</c>, the entity's source key, type <c>ContainerRelease</c> or
/// <c>CollectionRelease</c>, status <c>Detected</c>) with <c>game_update_entities</c> rows for the entity and each of its
/// items. Does nothing when the catalogue was empty at the start of the run (the first import is not a release). The rows
/// are keyed by <c>(game, source name, source key)</c> and existing rows are left as they are, so a rerun adds nothing.
/// </summary>
public sealed partial class ReleaseDetectionStep(
    VirtualEconomyIndexDbContext database,
    ISlugAllocator slugAllocator,
    CatalogueContainerImportLog importLog,
    ILogger<ReleaseDetectionStep> logger) : ICatalogueImportStep
{
    public const int StepOrder = 700;

    public const string TableName = "game_updates";

    public const string EntityType = "GameUpdate";

    private const string PlaceholderSlugPrefix = "~";

    private const int TitleLength = 200;

    public int Order => StepOrder;

    public async Task<CatalogueImportCounts> ExecuteAsync(
        CounterStrike2CatalogueSnapshot snapshot,
        CatalogueImportContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.WasCatalogueEmptyAtStart || importLog.Candidates.Count == 0)
        {
            return new CatalogueImportCounts(TableName, 0, 0, 0);
        }

        var gameIdentifier = context.GameIdentifier;
        var candidates = importLog.Candidates.OrderBy(candidate => candidate.SourceKey, StringComparer.Ordinal).ToList();
        var sourceKeys = candidates.Select(candidate => candidate.SourceKey).ToList();

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        var existing = await database.Set<GameUpdate>()
            .AsNoTracking()
            .Where(update => update.GameIdentifier == gameIdentifier
                && update.SourceName == GameUpdateSourceName.CatalogueImport
                && sourceKeys.Contains(update.SourceKey))
            .Select(update => new { update.Identifier, update.SourceKey })
            .ToDictionaryAsync(update => update.SourceKey, update => update.Identifier, StringComparer.Ordinal, cancellationToken);

        var inserted = new List<(GameUpdate Update, CatalogueReleaseCandidate Candidate)>();
        foreach (var candidate in candidates.Where(candidate => !existing.ContainsKey(candidate.SourceKey)))
        {
            var title = candidate.Name.Length > TitleLength ? candidate.Name[..TitleLength] : candidate.Name;
            var update = new GameUpdate
            {
                GameIdentifier = gameIdentifier,
                UpdateType = candidate.EntityType == GameUpdateEntityType.Container ? GameUpdateType.ContainerRelease : GameUpdateType.CollectionRelease,
                SourceName = GameUpdateSourceName.CatalogueImport,
                SourceKey = candidate.SourceKey,
                Title = title,
                Slug = PlaceholderSlugPrefix + inserted.Count.ToString(CultureInfo.InvariantCulture),
                PublishedAtUtc = context.NowUtc,
                DetectedAtUtc = context.NowUtc,
                Status = GameUpdateStatus.Detected,
                CreatedAtUtc = context.NowUtc,
            };
            database.Set<GameUpdate>().Add(update);
            inserted.Add((update, candidate));
        }

        await database.SaveChangesAsync(cancellationToken);

        foreach (var (update, candidate) in inserted)
        {
            var slug = await slugAllocator.AllocateAsync(
                ScopeKeys.ForUpdates(gameIdentifier), update.Title, EntityType, update.Identifier, cancellationToken);
            update.Slug = slug.Value;
            existing[candidate.SourceKey] = update.Identifier;
        }

        await database.SaveChangesAsync(cancellationToken);

        var updateIdentifiers = existing.Values.ToList();
        var storedEntities = await database.Set<GameUpdateEntity>()
            .AsNoTracking()
            .Where(entity => updateIdentifiers.Contains(entity.GameUpdateIdentifier))
            .Select(entity => new { entity.GameUpdateIdentifier, entity.EntityType, entity.EntityIdentifier })
            .ToListAsync(cancellationToken);
        var known = storedEntities.Select(entity => (entity.GameUpdateIdentifier, entity.EntityType, entity.EntityIdentifier)).ToHashSet();

        var entitiesAdded = 0;
        foreach (var candidate in candidates)
        {
            var updateIdentifier = existing[candidate.SourceKey];
            var entities = candidate.ItemIdentifiers
                .Select(itemIdentifier => (Type: GameUpdateEntityType.Item, Identifier: itemIdentifier))
                .Prepend((Type: candidate.EntityType, Identifier: candidate.EntityIdentifier));
            foreach (var (entityType, entityIdentifier) in entities)
            {
                if (!known.Add((updateIdentifier, entityType, entityIdentifier)))
                {
                    continue;
                }

                database.Set<GameUpdateEntity>().Add(new GameUpdateEntity
                {
                    GameUpdateIdentifier = updateIdentifier,
                    EntityType = entityType,
                    EntityIdentifier = entityIdentifier,
                });
                entitiesAdded++;
            }
        }

        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        database.ChangeTracker.Clear();

        LogCounts(logger, inserted.Count, candidates.Count - inserted.Count, entitiesAdded);
        return new CatalogueImportCounts(TableName, inserted.Count, 0, candidates.Count - inserted.Count);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "ReleaseDetectionStep: game_updates {Added} added, {Unchanged} unchanged; game_update_entities {EntitiesAdded} added.")]
    private static partial void LogCounts(ILogger logger, int added, int unchanged, int entitiesAdded);
}
