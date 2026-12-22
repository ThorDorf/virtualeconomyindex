using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJobContainers;

/// <summary>
/// Step 600: upserts <c>collections</c> by <c>(game_identifier, source_key)</c> and inserts the missing
/// <c>collection_items</c> rows, in one transaction. A new collection gets its slug from <see cref="ISlugAllocator"/> in the
/// transaction that creates it (placeholder first, as <c>ItemImportStep</c> does); an existing collection never has its
/// slug or source key changed. Never deletes a row.
/// </summary>
public sealed partial class CollectionImportStep(
    VirtualEconomyIndexDbContext database,
    ISlugAllocator slugAllocator,
    CatalogueContainerImportLog importLog,
    IOptions<CatalogueContainerImportOptions> options,
    ILogger<CollectionImportStep> logger) : ICatalogueImportStep
{
    public const int StepOrder = 600;

    public const string TableName = "collections";

    public const string EntityType = "Collection";

    /// <summary>Starts the placeholder of a new row; a generated slug never contains it (data model section 4).</summary>
    private const string PlaceholderSlugPrefix = "~";

    public int Order => StepOrder;

    public async Task<CatalogueImportCounts> ExecuteAsync(
        CounterStrike2CatalogueSnapshot snapshot,
        CatalogueImportContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(context);

        var gameIdentifier = context.GameIdentifier;
        var items = await CatalogueItemLookup.ReadAsync(database, gameIdentifier, cancellationToken);
        var planned = snapshot.Collections
            .Where(collection => !string.IsNullOrWhiteSpace(collection.SourceKey) && !string.IsNullOrWhiteSpace(collection.Name))
            .GroupBy(collection => collection.SourceKey, StringComparer.Ordinal)
            .Select(group => group.First())
            .OrderBy(collection => collection.SourceKey, StringComparer.Ordinal)
            .ToList();

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        // Read without the entity: the MySQL provider cannot read a DATE column into DateOnly.
        var stored = await database.Set<Collection>()
            .AsNoTracking()
            .Where(collection => collection.GameIdentifier == gameIdentifier)
            .Select(collection => new StoredCollection
            {
                Identifier = collection.Identifier,
                SourceKey = collection.SourceKey,
                Name = collection.Name,
                ImageSourceUrl = collection.ImageSourceUrl,
                ReleasedOnYear = collection.ReleasedOn.HasValue ? collection.ReleasedOn.Value.Year : null,
                ReleasedOnMonth = collection.ReleasedOn.HasValue ? collection.ReleasedOn.Value.Month : null,
                ReleasedOnDay = collection.ReleasedOn.HasValue ? collection.ReleasedOn.Value.Day : null,
            })
            .ToDictionaryAsync(collection => collection.SourceKey, StringComparer.Ordinal, cancellationToken);

        int added = 0, changed = 0, unchanged = 0;
        var inserted = new List<(Collection Collection, CatalogueCollection Source)>();
        var identifierBySourceKey = stored.ToDictionary(entry => entry.Key, entry => entry.Value.Identifier, StringComparer.Ordinal);
        foreach (var source in planned)
        {
            var imageSourceUrl = string.IsNullOrWhiteSpace(source.ImageUrl) ? null : source.ImageUrl;
            var releasedOn = CatalogueImportPlanBuilder.ParseReleaseDate(source.ReleaseDate);
            if (!stored.TryGetValue(source.SourceKey, out var existing))
            {
                var collection = new Collection
                {
                    GameIdentifier = gameIdentifier,
                    SourceKey = source.SourceKey,
                    Name = source.Name,
                    Slug = PlaceholderSlugPrefix + inserted.Count.ToString(CultureInfo.InvariantCulture),
                    ImageSourceUrl = imageSourceUrl,
                    ReleasedOn = releasedOn,
                    CreatedAtUtc = context.NowUtc,
                };
                database.Set<Collection>().Add(collection);
                inserted.Add((collection, source));
                added++;
            }
            else if (ApplyChanges(existing, source.Name, imageSourceUrl, releasedOn))
            {
                changed++;
            }
            else
            {
                unchanged++;
            }
        }

        await database.SaveChangesAsync(cancellationToken);

        // In order of source key, so a collision gives -2 to the later key (data model section 4).
        foreach (var (collection, source) in inserted)
        {
            var slug = await slugAllocator.AllocateAsync(
                ScopeKeys.ForCollections(gameIdentifier), source.Name, EntityType, collection.Identifier, cancellationToken);
            collection.Slug = slug.Value;
            identifierBySourceKey[source.SourceKey] = collection.Identifier;
        }

        await database.SaveChangesAsync(cancellationToken);

        var itemsAdded = await InsertMissingItemsAsync(planned, identifierBySourceKey, items, gameIdentifier, options.Value.InsertBatchSize, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        database.ChangeTracker.Clear();

        foreach (var (collection, source) in inserted)
        {
            importLog.Add(new CatalogueReleaseCandidate(
                GameUpdateEntityType.Collection,
                source.SourceKey,
                source.Name,
                collection.Identifier,
                source.ItemSourceKeys.Where(items.ContainsKey).Select(key => items[key].PricedIdentifier).Distinct().Order().ToList()));
        }

        LogCounts(logger, added, changed, unchanged, itemsAdded);
        return new CatalogueImportCounts(TableName, added, changed, unchanged);
    }

    private async Task<int> InsertMissingItemsAsync(
        List<CatalogueCollection> planned,
        Dictionary<string, int> identifierBySourceKey,
        Dictionary<string, CatalogueItemLookup.Entry> items,
        short gameIdentifier,
        int batchSize,
        CancellationToken cancellationToken)
    {
        var replacedIdentifiers = CatalogueItemLookup.ReplacedIdentifiers(items);
        await database.Set<CollectionItem>()
            .Where(row => replacedIdentifiers.Contains(row.ItemIdentifier))
            .ExecuteDeleteAsync(cancellationToken);

        var stored = await database.Set<CollectionItem>()
            .AsNoTracking()
            .Where(row => row.Item!.GameIdentifier == gameIdentifier)
            .Select(row => new { row.CollectionIdentifier, row.ItemIdentifier })
            .ToListAsync(cancellationToken);
        var known = stored.Select(row => (row.CollectionIdentifier, row.ItemIdentifier)).ToHashSet();

        var pending = 0;
        var itemsAdded = 0;
        foreach (var source in planned)
        {
            var collectionIdentifier = identifierBySourceKey[source.SourceKey];
            foreach (var itemSourceKey in source.ItemSourceKeys)
            {
                if (!items.TryGetValue(itemSourceKey, out var item) || !known.Add((collectionIdentifier, item.PricedIdentifier)))
                {
                    continue;
                }

                database.Set<CollectionItem>().Add(new CollectionItem { CollectionIdentifier = collectionIdentifier, ItemIdentifier = item.PricedIdentifier });
                itemsAdded++;
                if (++pending >= batchSize)
                {
                    await database.SaveChangesAsync(cancellationToken);
                    pending = 0;
                }
            }
        }

        await database.SaveChangesAsync(cancellationToken);
        return itemsAdded;
    }

    /// <summary>Marks the columns that differ as modified on a stub of the row; returns false when none differs.</summary>
    private bool ApplyChanges(StoredCollection stored, string name, string? imageSourceUrl, DateOnly? releasedOn)
    {
        var stub = new Collection { Identifier = stored.Identifier };
        var entry = database.Attach(stub);
        var isChanged = false;

        void Set<TValue>(System.Linq.Expressions.Expression<Func<Collection, TValue>> property, TValue value)
        {
            var propertyEntry = entry.Property(property);
            propertyEntry.CurrentValue = value;
            propertyEntry.IsModified = true;
            isChanged = true;
        }

        if (!string.Equals(stored.Name, name, StringComparison.Ordinal))
        {
            Set(collection => collection.Name, name);
        }

        if (!string.Equals(stored.ImageSourceUrl, imageSourceUrl, StringComparison.Ordinal))
        {
            Set(collection => collection.ImageSourceUrl, imageSourceUrl);
        }

        // A missing release date leaves the stored one.
        if (releasedOn is { } date && stored.ReleasedOn != date)
        {
            Set(collection => collection.ReleasedOn, releasedOn);
        }

        if (!isChanged)
        {
            entry.State = EntityState.Detached;
        }

        return isChanged;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "CollectionImportStep: collections {Added} added, {Changed} changed, {Unchanged} unchanged; collection_items {ItemsAdded} added.")]
    private static partial void LogCounts(ILogger logger, int added, int changed, int unchanged, int itemsAdded);

    private sealed class StoredCollection
    {
        public int Identifier { get; init; }

        public string SourceKey { get; init; } = string.Empty;

        public string Name { get; init; } = string.Empty;

        public string? ImageSourceUrl { get; init; }

        public int? ReleasedOnYear { get; init; }

        public int? ReleasedOnMonth { get; init; }

        public int? ReleasedOnDay { get; init; }

        public DateOnly? ReleasedOn =>
            this is { ReleasedOnYear: { } year, ReleasedOnMonth: { } month, ReleasedOnDay: { } day } ? new DateOnly(year, month, day) : null;
    }
}
