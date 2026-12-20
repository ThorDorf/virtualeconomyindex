using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>
/// Step 300: upserts <c>items</c> by <c>(game_identifier, source_key)</c> in batches, each in its own transaction.
/// The new rows of a batch get their slugs from one <see cref="ISlugAllocator.AllocateManyAsync"/> call in the
/// transaction that creates them (data model section 4, "Stability"): the rows are inserted with a placeholder that no
/// generated slug can equal, the allocator issues the slugs for the new identifiers in a bounded number of statements,
/// and the slugs are written before the transaction commits. An existing row is updated only in the columns whose value
/// differs; its <c>slug</c>, <c>source_key</c>, <c>status</c> and <c>description</c> are never changed. Items missing
/// from the snapshot are not touched.
/// </summary>
public sealed class ItemImportStep(
    VirtualEconomyIndexDbContext database,
    CatalogueImportPlanProvider planProvider,
    ISlugAllocator slugAllocator,
    IOptions<CatalogueImportJobOptions> options,
    TimeProvider timeProvider) : ICatalogueImportStep
{
    public const int StepOrder = 300;

    public const string TableName = "items";

    public const string EntityType = "Item";

    /// <summary>Starts the placeholder of a new row; a generated slug never contains it (data model section 4, rule 4).</summary>
    private const string PlaceholderSlugPrefix = "~";

    public int Order => StepOrder;

    public async Task<CatalogueImportCounts> ExecuteAsync(
        CounterStrike2CatalogueSnapshot snapshot,
        CatalogueImportContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var plan = await planProvider.GetPlanAsync(snapshot, context.GameIdentifier, cancellationToken);
        var gameIdentifier = context.GameIdentifier;
        var references = await ReadReferencesAsync(gameIdentifier, cancellationToken);

        int added = 0, changed = 0, unchanged = 0;
        var nextBatchIndex = await CatalogueImportBatches.RunAsync(
            plan.Items,
            options.Value.BatchSize,
            context,
            timeProvider,
            async batch =>
            {
                var (batchAdded, batchChanged, batchUnchanged) = await WriteBatchAsync(batch, references, context, cancellationToken);
                added += batchAdded;
                changed += batchChanged;
                unchanged += batchUnchanged;
            });

        return new CatalogueImportCounts(TableName, added, changed, unchanged) { NextBatchIndex = nextBatchIndex };
    }

    private async Task<(int Added, int Changed, int Unchanged)> WriteBatchAsync(
        IReadOnlyList<PlannedItem> batch,
        References references,
        CatalogueImportContext context,
        CancellationToken cancellationToken)
    {
        var gameIdentifier = context.GameIdentifier;
        var sourceKeys = batch.Select(item => item.SourceKey).ToList();

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        // Read without the entity: the MySQL provider cannot read a DATE column into DateOnly.
        var existing = await database.Set<Item>()
            .AsNoTracking()
            .Where(item => item.GameIdentifier == gameIdentifier && sourceKeys.Contains(item.SourceKey))
            .Select(item => new StoredItem
            {
                Identifier = item.Identifier,
                SourceKey = item.SourceKey,
                ItemClassIdentifier = item.ItemClassIdentifier,
                CategoryIdentifier = item.CategoryIdentifier,
                RarityIdentifier = item.RarityIdentifier,
                Name = item.Name,
                ImageSourceUrl = item.ImageSourceUrl,
                ReleasedOnYear = item.ReleasedOn.HasValue ? item.ReleasedOn.Value.Year : null,
                ReleasedOnMonth = item.ReleasedOn.HasValue ? item.ReleasedOn.Value.Month : null,
                ReleasedOnDay = item.ReleasedOn.HasValue ? item.ReleasedOn.Value.Day : null,
                AttributesJson = item.AttributesJson,
            })
            .ToDictionaryAsync(item => item.SourceKey, StringComparer.Ordinal, cancellationToken);

        int added = 0, changed = 0, unchanged = 0;
        var inserted = new List<(Item Item, PlannedItem Planned)>();
        foreach (var planned in batch)
        {
            var values = references.Resolve(planned);
            if (!existing.TryGetValue(planned.SourceKey, out var stored))
            {
                var item = new Item
                {
                    GameIdentifier = gameIdentifier,
                    ItemClassIdentifier = values.ItemClassIdentifier,
                    CategoryIdentifier = values.CategoryIdentifier,
                    RarityIdentifier = values.RarityIdentifier,
                    SourceKey = planned.SourceKey,
                    Name = planned.Name,
                    Slug = PlaceholderSlugPrefix + inserted.Count.ToString(CultureInfo.InvariantCulture),
                    ImageSourceUrl = planned.ImageSourceUrl,
                    ReleasedOn = planned.ReleasedOn,
                    Status = ItemStatus.Active,
                    AttributesJson = values.AttributesJson,
                    UpdatedAtUtc = context.NowUtc,
                    CreatedAtUtc = context.NowUtc,
                };
                database.Set<Item>().Add(item);
                inserted.Add((item, planned));
                added++;
            }
            else if (ApplyChanges(stored, planned, values, context.NowUtc))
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
        // One bounded set of statements for the whole batch, not a round of statements per row.
        if (inserted.Count > 0)
        {
            var slugs = await slugAllocator.AllocateManyAsync(
                ScopeKeys.ForItems(gameIdentifier),
                EntityType,
                inserted.Select(entry => new SlugRequest(entry.Planned.Name, entry.Item.Identifier)).ToList(),
                cancellationToken);
            for (var index = 0; index < inserted.Count; index++)
            {
                inserted[index].Item.Slug = slugs[index].Value;
            }
        }

        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        database.ChangeTracker.Clear();
        return (added, changed, unchanged);
    }

    /// <summary>Marks the columns that differ as modified on a stub of the row; returns false when none differs.</summary>
    private bool ApplyChanges(StoredItem stored, PlannedItem planned, ResolvedValues values, DateTime nowUtc)
    {
        var stub = new Item { Identifier = stored.Identifier };
        var entry = database.Attach(stub);
        var isChanged = false;

        void Set<TValue>(System.Linq.Expressions.Expression<Func<Item, TValue>> property, TValue value)
        {
            var propertyEntry = entry.Property(property);
            propertyEntry.CurrentValue = value;
            propertyEntry.IsModified = true;
            isChanged = true;
        }

        if (stored.ItemClassIdentifier != values.ItemClassIdentifier)
        {
            Set(item => item.ItemClassIdentifier, values.ItemClassIdentifier);
        }

        if (stored.CategoryIdentifier != values.CategoryIdentifier)
        {
            Set(item => item.CategoryIdentifier, values.CategoryIdentifier);
        }

        if (stored.RarityIdentifier != values.RarityIdentifier)
        {
            Set(item => item.RarityIdentifier, values.RarityIdentifier);
        }

        if (!string.Equals(stored.Name, planned.Name, StringComparison.Ordinal))
        {
            Set(item => item.Name, planned.Name);
        }

        if (!string.Equals(stored.ImageSourceUrl, planned.ImageSourceUrl, StringComparison.Ordinal))
        {
            Set(item => item.ImageSourceUrl, planned.ImageSourceUrl);
        }

        // The source gives a release date only for containers; a missing date leaves the stored one.
        if (planned.ReleasedOn is { } releasedOn && stored.ReleasedOn != releasedOn)
        {
            Set(item => item.ReleasedOn, planned.ReleasedOn);
        }

        if (!AttributesEqual(stored.AttributesJson, planned.Attributes))
        {
            Set(item => item.AttributesJson, values.AttributesJson);
        }

        if (isChanged)
        {
            Set(item => item.UpdatedAtUtc, nowUtc);
        }
        else
        {
            entry.State = EntityState.Detached;
        }

        return isChanged;
    }

    /// <summary>Compares by value: MySQL stores JSON in its own normal form, so the text differs from what was written.</summary>
    private static bool AttributesEqual(string? storedJson, CounterStrike2ItemAttributes? planned)
    {
        if (planned is null)
        {
            return string.IsNullOrWhiteSpace(storedJson);
        }

        return Equals(GameAttributeSerializer.Deserialize<CounterStrike2ItemAttributes>(storedJson), planned);
    }

    private async Task<References> ReadReferencesAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        var classes = await database.Set<ItemClass>()
            .AsNoTracking()
            .Where(itemClass => itemClass.GameIdentifier == gameIdentifier)
            .ToDictionaryAsync(itemClass => itemClass.ClassKey, itemClass => itemClass.Identifier, StringComparer.Ordinal, cancellationToken);
        var categories = await database.Set<ItemCategory>()
            .AsNoTracking()
            .Where(category => category.GameIdentifier == gameIdentifier)
            .ToDictionaryAsync(category => category.Path, category => category.Identifier, StringComparer.Ordinal, cancellationToken);
        var rarities = await database.Set<Rarity>()
            .AsNoTracking()
            .Where(rarity => rarity.GameIdentifier == gameIdentifier)
            .ToDictionaryAsync(rarity => rarity.RarityKey, rarity => rarity.Identifier, StringComparer.Ordinal, cancellationToken);
        return new References(classes, categories, rarities);
    }

    private sealed record ResolvedValues(short ItemClassIdentifier, int? CategoryIdentifier, short? RarityIdentifier, string? AttributesJson);

    private sealed record References(
        Dictionary<string, short> ClassIdentifiers,
        Dictionary<string, int> CategoryIdentifiers,
        Dictionary<string, short> RarityIdentifiers)
    {
        /// <exception cref="CatalogueImportException">The item's class has no <c>item_classes</c> row, or its category or rarity was not imported.</exception>
        public ResolvedValues Resolve(PlannedItem planned)
        {
            if (!ClassIdentifiers.TryGetValue(planned.ItemClassKey, out var classIdentifier))
            {
                throw new CatalogueImportException($"The item class '{planned.ItemClassKey}' of item '{planned.SourceKey}' has no item_classes row for this game.");
            }

            int? categoryIdentifier = null;
            if (planned.CategoryPath is not null)
            {
                categoryIdentifier = CategoryIdentifiers.TryGetValue(planned.CategoryPath, out var found)
                    ? found
                    : throw new CatalogueImportException($"The category '{planned.CategoryPath}' of item '{planned.SourceKey}' was not imported.");
            }

            short? rarityIdentifier = null;
            if (planned.RarityKey is not null)
            {
                rarityIdentifier = RarityIdentifiers.TryGetValue(planned.RarityKey, out var found)
                    ? found
                    : throw new CatalogueImportException($"The rarity '{planned.RarityKey}' of item '{planned.SourceKey}' was not imported.");
            }

            var attributesJson = planned.Attributes is null ? null : GameAttributeSerializer.Serialize(planned.Attributes);
            return new ResolvedValues(classIdentifier, categoryIdentifier, rarityIdentifier, attributesJson);
        }
    }

    private sealed class StoredItem
    {
        public int Identifier { get; init; }

        public string SourceKey { get; init; } = string.Empty;

        public short ItemClassIdentifier { get; init; }

        public int? CategoryIdentifier { get; init; }

        public short? RarityIdentifier { get; init; }

        public string Name { get; init; } = string.Empty;

        public string? ImageSourceUrl { get; init; }

        public int? ReleasedOnYear { get; init; }

        public int? ReleasedOnMonth { get; init; }

        public int? ReleasedOnDay { get; init; }

        public string? AttributesJson { get; init; }

        public DateOnly? ReleasedOn =>
            this is { ReleasedOnYear: { } year, ReleasedOnMonth: { } month, ReleasedOnDay: { } day } ? new DateOnly(year, month, day) : null;
    }
}
