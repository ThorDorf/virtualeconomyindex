using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.RuneScapeCatalogueImportJob;

/// <summary>
/// Creates and updates the catalogue of a RuneScape game from the item list of the RuneScape wiki (EXP-010; the pattern
/// of <see cref="CatalogueImportJob.CatalogueImportJob"/>): the two categories, then per item its one <c>standard</c> variant
/// and the mapping to the item identifier of the game, by which prices are matched. Never deletes a row, never changes a slug.
/// With the connector switched off it does nothing. A missing game or exchange and a paused source are failures, so the
/// scheduler tries again soon and not a day later.
/// </summary>
public sealed partial class RuneScapeCatalogueImportJob(
    string gameName,
    VirtualEconomyIndexDbContext database,
    IRuneScapeWikiItemClient itemClient,
    ISlugAllocator slugAllocator,
    ICacheInvalidationEventWriter cacheInvalidationEventWriter,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<RuneScapeCatalogueImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger<RuneScapeCatalogueImportJob> logger) : IBackgroundJob
{
    private const string ItemEntityType = "Item";
    private const string CategoryEntityType = "ItemCategory";
    private const string VariantEntityType = "ItemVariant";
    private const string StandardVariantName = "Standard";

    /// <summary>Starts the placeholder of a new row's slug; a generated slug never contains it (data model section 4, rule 4).</summary>
    private const string PlaceholderSlugPrefix = "~";

    public string Name => gameName + "CatalogueImportJob";

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Get(gameName);
        if (!connectorOptions.Get(settings.ConnectorName).Enabled)
        {
            return JobStepResult.Completed(0, 0, "The connector is switched off.");
        }

        var gameIdentifier = await database.Set<Game>().Where(game => game.Slug == settings.GameSlug)
            .Select(game => (short?)game.Identifier).SingleOrDefaultAsync(cancellationToken);
        var marketplaceIdentifier = await database.Set<Marketplace>().Where(marketplace => marketplace.Slug == settings.MarketplaceSlug)
            .Select(marketplace => (short?)marketplace.Identifier).SingleOrDefaultAsync(cancellationToken);
        if (gameIdentifier is not { } game || marketplaceIdentifier is not { } exchange)
        {
            throw new CatalogueImportException($"The game '{settings.GameSlug}' or its exchange '{settings.MarketplaceSlug}' does not exist yet.");
        }

        var items = await itemClient.GetItemsAsync(settings.ConnectorName, cancellationToken);
        if (items.Count < settings.MinimumItems)
        {
            throw new CatalogueImportException(string.Create(
                CultureInfo.InvariantCulture,
                $"The item list has {items.Count} items; at least {settings.MinimumItems} are required. Nothing was written."));
        }

        // A list with an identifier twice would break the unique keys; the first row wins.
        items = [.. items.DistinctBy(item => item.Identifier)];
        var categories = await ImportCategoriesAsync(game, cancellationToken);
        var classIdentifier = await ReadItemClassIdentifierAsync(game, cancellationToken);
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var importContext = new CatalogueImportContext(game, false, nowUtc)
        {
            FirstBatchIndex = int.TryParse(context.SavedState, NumberStyles.None, CultureInfo.InvariantCulture, out var saved) ? saved : 0,
            DeadlineUtc = context.DeadlineUtc,
        };

        int added = 0, changed = 0;
        var nextBatchIndex = await CatalogueImportBatches.RunAsync(items, settings.BatchSize, importContext, timeProvider, async batch =>
        {
            var counts = await WriteBatchAsync(batch, game, exchange, classIdentifier, categories, nowUtc, cancellationToken);
            added += counts.Added;
            changed += counts.Changed;
        });

        await RefreshItemCountsAsync(game, cancellationToken);
        if (added > 0)
        {
            await cacheInvalidationEventWriter.WriteAsync([CacheTags.Catalogue(game)], purgesEdge: true, cancellationToken);
        }

        LogImported(Name, items.Count, added, changed);
        var summary = string.Create(CultureInfo.InvariantCulture, $"{items.Count} items listed, {added} added, {changed} changed.");
        return nextBatchIndex is { } next
            ? JobStepResult.Continue(next.ToString(CultureInfo.InvariantCulture), added + changed, 0, items.Count - (next * settings.BatchSize), summary)
            : JobStepResult.Completed(added + changed, 0, summary);
    }

    /// <summary>Creates the missing categories; returns the identifier of each by name.</summary>
    private async Task<Dictionary<string, int>> ImportCategoriesAsync(short game, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var classIdentifier = await ReadItemClassIdentifierAsync(game, cancellationToken);
        var categories = await database.Set<ItemCategory>()
            .Where(category => category.GameIdentifier == game && category.ParentCategoryIdentifier == null)
            .ToDictionaryAsync(category => category.Name, StringComparer.Ordinal, cancellationToken);
        for (short index = 0; index < RuneScapeCategories.Names.Count; index++)
        {
            var name = RuneScapeCategories.Names[index];
            if (categories.ContainsKey(name))
            {
                continue;
            }

            var category = new ItemCategory
            {
                GameIdentifier = game,
                ItemClassIdentifier = classIdentifier,
                Path = PlaceholderSlugPrefix,
                Slug = PlaceholderSlugPrefix,
                Name = name,
                SortOrder = index,
                CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime,
            };
            database.Set<ItemCategory>().Add(category);
            await database.SaveChangesAsync(cancellationToken);
            var slug = await slugAllocator.AllocateAsync(ScopeKeys.ForCategories(game, null), name, CategoryEntityType, category.Identifier, cancellationToken);
            category.Slug = slug.Value;
            category.Path = slug.Value;
            await database.SaveChangesAsync(cancellationToken);
            categories.Add(name, category);
        }

        await transaction.CommitAsync(cancellationToken);
        database.ChangeTracker.Clear();
        return categories.ToDictionary(entry => entry.Key, entry => entry.Value.Identifier, StringComparer.Ordinal);
    }

    private async Task<short> ReadItemClassIdentifierAsync(short game, CancellationToken cancellationToken)
    {
        var classKey = options.Get(gameName).ItemClassKey;
        return await database.Set<ItemClass>()
            .Where(itemClass => itemClass.GameIdentifier == game && itemClass.ClassKey == classKey)
            .Select(itemClass => (short?)itemClass.Identifier)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new CatalogueImportException($"The game has no item_classes row with the class key '{classKey}' (CatalogueImport:{gameName}:ItemClassKey).");
    }

    private async Task<(int Added, int Changed)> WriteBatchAsync(
        IReadOnlyList<RuneScapeWikiItem> batch,
        short game,
        short exchange,
        short classIdentifier,
        Dictionary<string, int> categories,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var entries = batch
            .Select(item => (
                SourceKey: item.Identifier.ToString(CultureInfo.InvariantCulture),
                item.Name,
                Attributes: new RuneScapeItem(item.Identifier, item.IsMembersOnly, item.BuyLimit, item.LowAlchemyValue, item.HighAlchemyValue, item.StoreValue)))
            .ToList();
        var picturePattern = CompositeFormat.Parse(options.Get(gameName).PictureAddressPattern);
        var sourceKeys = entries.Select(entry => entry.SourceKey).ToList();

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        // Read without the entity: the MySQL provider cannot read a DATE column into DateOnly.
        var stored = await database.Set<Item>()
            .Where(item => item.GameIdentifier == game && sourceKeys.Contains(item.SourceKey))
            .Select(item => new { item.Identifier, item.SourceKey, item.Name, item.CategoryIdentifier, item.ImageSourceUrl, item.AttributesJson })
            .ToDictionaryAsync(item => item.SourceKey, StringComparer.Ordinal, cancellationToken);

        var added = new List<(Item Item, ItemVariant Variant)>();
        var changedCount = 0;
        foreach (var (sourceKey, name, attributes) in entries)
        {
            var picture = string.Format(CultureInfo.InvariantCulture, picturePattern, sourceKey);
            int? category = categories[RuneScapeCategories.GetCategoryName(attributes)];
            if (!stored.TryGetValue(sourceKey, out var current))
            {
                var item = new Item
                {
                    GameIdentifier = game,
                    ItemClassIdentifier = classIdentifier,
                    CategoryIdentifier = category,
                    SourceKey = sourceKey,
                    Name = name,
                    Slug = PlaceholderSlugPrefix + sourceKey,
                    ImageSourceUrl = picture,
                    Status = ItemStatus.Active,
                    AttributesJson = GameAttributeSerializer.Serialize(attributes),
                    UpdatedAtUtc = nowUtc,
                    CreatedAtUtc = nowUtc,
                };
                database.Set<Item>().Add(item);
                added.Add((item, new ItemVariant
                {
                    GameIdentifier = game,
                    MarketHashName = null,
                    Slug = PlaceholderSlugPrefix,
                    Label = StandardVariantName,
                    Status = ItemStatus.Active,
                    CreatedAtUtc = nowUtc,
                }));
            }
            else if (!string.Equals(current.Name, name, StringComparison.Ordinal)
                || current.CategoryIdentifier != category
                || !string.Equals(current.ImageSourceUrl, picture, StringComparison.Ordinal)
                || !Equals(GameAttributeSerializer.Deserialize<RuneScapeItem>(current.AttributesJson), attributes))
            {
                var attributesJson = GameAttributeSerializer.Serialize(attributes);
                await database.Set<Item>()
                    .Where(item => item.Identifier == current.Identifier)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(item => item.Name, name)
                            .SetProperty(item => item.CategoryIdentifier, category)
                            .SetProperty(item => item.ImageSourceUrl, picture)
                            .SetProperty(item => item.AttributesJson, attributesJson)
                            .SetProperty(item => item.UpdatedAtUtc, nowUtc),
                        cancellationToken);
                changedCount++;
            }
        }

        if (added.Count > 0)
        {
            await database.SaveChangesAsync(cancellationToken);
            foreach (var (item, variant) in added)
            {
                variant.ItemIdentifier = item.Identifier;
                database.Set<ItemVariant>().Add(variant);
            }

            await database.SaveChangesAsync(cancellationToken);
            foreach (var (item, variant) in added)
            {
                // In the order of the list, so a repeated name gives -2 to the later item (data model section 4).
                item.Slug = (await slugAllocator.AllocateAsync(ScopeKeys.ForItems(game), item.Name, ItemEntityType, item.Identifier, cancellationToken)).Value;
                variant.Slug = (await slugAllocator.AllocateAsync(ScopeKeys.ForVariants(item.Identifier), StandardVariantName, VariantEntityType, variant.Identifier, cancellationToken)).Value;
                item.DefaultVariantIdentifier = variant.Identifier;
                database.Set<MarketplaceVariantMapping>().Add(new MarketplaceVariantMapping
                {
                    MarketplaceIdentifier = exchange,
                    ExternalItemIdentifier = item.SourceKey,
                    VariantIdentifier = variant.Identifier,
                });
            }

            await database.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        database.ChangeTracker.Clear();
        return (added.Count, changedCount);
    }

    private async Task RefreshItemCountsAsync(short game, CancellationToken cancellationToken)
    {
        await database.Set<ItemCategory>()
            .Where(category => category.GameIdentifier == game)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    category => category.ItemCount,
                    category => database.Set<Item>().Count(item => item.CategoryIdentifier == category.Identifier)),
                cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: {ListedCount} items listed, {AddedCount} added, {ChangedCount} changed.")]
    private partial void LogImported(string jobName, int listedCount, int addedCount, int changedCount);
}
