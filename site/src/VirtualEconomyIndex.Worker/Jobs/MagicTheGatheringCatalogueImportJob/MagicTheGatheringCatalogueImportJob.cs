using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringCatalogueImportJob;

/// <summary>
/// Creates the catalogue rows of the pilot Magic: The Gathering cards from the frozen list of <see cref="PilotCardListStore"/>
/// (EXP-043; the pattern of <see cref="CatalogueImportJob.CatalogueImportJob"/>). While no <c>games</c> row has the slug
/// <c>CatalogueImport:MagicTheGathering:GameSlug</c> the job does nothing. Otherwise, in one transaction per step: the
/// rarities and the top-level categories, then batches of cards (item, its one <c>standard</c> variant, its mapping to the
/// Scryfall card identifier), then <c>item_categories.item_count</c>. Never deletes a row and never changes a slug.
/// </summary>
public sealed partial class MagicTheGatheringCatalogueImportJob(
    VirtualEconomyIndexDbContext database,
    PilotCardListStore pilotCardListStore,
    ISlugAllocator slugAllocator,
    ICacheInvalidationEventWriter cacheInvalidationEventWriter,
    IOptions<MagicTheGatheringCatalogueImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger<MagicTheGatheringCatalogueImportJob> logger) : IBackgroundJob
{
    public const string JobName = nameof(MagicTheGatheringCatalogueImportJob);

    public const string ItemEntityType = "Item";

    public const string CategoryEntityType = "ItemCategory";

    public const string VariantEntityType = "ItemVariant";

    /// <summary>The slug and the label of the one variant of every pilot card.</summary>
    public const string StandardVariantName = "Standard";

    /// <summary>Starts the placeholder of a new row's slug; a generated slug never contains it (data model section 4, rule 4).</summary>
    private const string PlaceholderSlugPrefix = "~";

    public string Name => JobName;

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        var gameIdentifiers = await database.Set<Game>()
            .AsNoTracking()
            .Where(game => game.Slug == settings.GameSlug)
            .Select(game => game.Identifier)
            .ToListAsync(cancellationToken);
        if (gameIdentifiers.Count != 1)
        {
            return JobStepResult.Completed(0, 0, "game missing");
        }

        var gameIdentifier = gameIdentifiers[0];
        var marketplaceIdentifiers = await database.Set<Marketplace>()
            .AsNoTracking()
            .Where(marketplace => marketplace.Slug == settings.MarketplaceSlug)
            .Select(marketplace => marketplace.Identifier)
            .ToListAsync(cancellationToken);
        if (marketplaceIdentifiers.Count != 1)
        {
            return JobStepResult.Completed(0, 0, "marketplace missing");
        }

        var marketplaceIdentifier = marketplaceIdentifiers[0];
        var cards = await pilotCardListStore.ReadAsync(cancellationToken);
        if (cards is null)
        {
            // The list's file is gone but its cards are imported: the rule must not run a second time and choose other cards.
            var importedCount = await database.Set<Item>().CountAsync(item => item.GameIdentifier == gameIdentifier, cancellationToken);
            if (importedCount >= settings.MinimumCards)
            {
                return JobStepResult.Completed(0, 0, "the pilot cards are already imported");
            }

            cards = await pilotCardListStore.SelectAsync(context.DeadlineUtc, cancellationToken);
            if (cards is null)
            {
                return JobStepResult.Completed(0, 0, "no prepared Scryfall file yet");
            }
        }

        if (cards.Count < settings.MinimumCards || cards.Count > settings.MaximumCards)
        {
            throw new CatalogueImportException(string.Create(
                CultureInfo.InvariantCulture,
                $"The pilot card list has {cards.Count} cards; between {settings.MinimumCards} and {settings.MaximumCards} are required. Nothing was written."));
        }

        var state = MagicTheGatheringCatalogueImportJobState.Deserialize(context.SavedState);
        if (state is null)
        {
            state = new MagicTheGatheringCatalogueImportJobState(0, false, []);
            state = state.Add(await ImportRaritiesAsync(gameIdentifier, cards, cancellationToken));
            state = state.Add(await ImportCategoriesAsync(gameIdentifier, cards, cancellationToken));
        }

        var references = await ReadReferencesAsync(gameIdentifier, cancellationToken);
        var importContext = new CatalogueImportContext(gameIdentifier, false, timeProvider.GetUtcNow().UtcDateTime)
        {
            FirstBatchIndex = state.NextBatchIndex,
            DeadlineUtc = context.DeadlineUtc,
        };

        var current = state;
        var nextBatchIndex = await CatalogueImportBatches.RunAsync(
            cards,
            settings.BatchSize,
            importContext,
            timeProvider,
            async batch =>
            {
                var batchCounts = await WriteBatchAsync(batch, references, marketplaceIdentifier, importContext, cancellationToken);
                foreach (var counts in batchCounts)
                {
                    current = current.Add(counts);
                }
            });
        state = current;

        if (nextBatchIndex is { } next)
        {
            var saved = state with { NextBatchIndex = next };
            return JobStepResult.Continue(
                saved.Serialize(),
                Processed(saved),
                0,
                cards.Count - (next * settings.BatchSize),
                string.Create(CultureInfo.InvariantCulture, $"Continues at batch {next}; {FormatCounts(saved)}"));
        }

        state = state.Add(await RefreshItemCountsAsync(gameIdentifier, cancellationToken));
        if (state.AnyRowAdded)
        {
            await cacheInvalidationEventWriter.WriteAsync([CacheTags.Catalogue(gameIdentifier)], purgesEdge: true, cancellationToken);
        }

        foreach (var counts in state.Counts)
        {
            LogCounts(JobName, counts.TableName, counts.Added, counts.Changed, counts.Unchanged);
        }

        return JobStepResult.Completed(Processed(state), 0, FormatCounts(state));
    }

    private static int Processed(MagicTheGatheringCatalogueImportJobState state) => state.Counts.Sum(counts => counts.Added + counts.Changed);

    private static string FormatCounts(MagicTheGatheringCatalogueImportJobState state) =>
        state.Counts.Count == 0
            ? "nothing imported"
            : string.Join(
                "; ",
                state.Counts.Select(counts => string.Create(
                    CultureInfo.InvariantCulture,
                    $"{counts.TableName}: {counts.Added} added, {counts.Changed} changed, {counts.Unchanged} unchanged")));

    /// <summary>Upserts <c>rarities</c> by <c>(game_identifier, rarity_key)</c> for the configured rarities.</summary>
    private async Task<TableCounts> ImportRaritiesAsync(short gameIdentifier, IReadOnlyList<PilotCard> cards, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        foreach (var rarityKey in cards.Select(card => card.Rarity).Distinct(StringComparer.Ordinal).Where(key => !settings.Rarities.ContainsKey(key)))
        {
            LogUnconfiguredRarity(logger, rarityKey);
        }

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var existing = await database.Set<Rarity>()
            .Where(rarity => rarity.GameIdentifier == gameIdentifier)
            .ToDictionaryAsync(rarity => rarity.RarityKey, StringComparer.Ordinal, cancellationToken);

        int added = 0, changed = 0, unchanged = 0;
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        foreach (var (rarityKey, configured) in settings.Rarities.OrderBy(entry => entry.Value.SortOrder).ThenBy(entry => entry.Key, StringComparer.Ordinal))
        {
            if (!existing.TryGetValue(rarityKey, out var rarity))
            {
                database.Set<Rarity>().Add(new Rarity
                {
                    GameIdentifier = gameIdentifier,
                    RarityKey = rarityKey,
                    Name = configured.Name,
                    ColourHex = configured.ColourHex,
                    SortOrder = (short)configured.SortOrder,
                    CreatedAtUtc = nowUtc,
                });
                added++;
                continue;
            }

            var isChanged = false;
            if (!string.Equals(rarity.Name, configured.Name, StringComparison.Ordinal))
            {
                rarity.Name = configured.Name;
                isChanged = true;
            }

            if (!string.Equals(rarity.ColourHex, configured.ColourHex, StringComparison.Ordinal))
            {
                rarity.ColourHex = configured.ColourHex;
                isChanged = true;
            }

            if (rarity.SortOrder != configured.SortOrder)
            {
                rarity.SortOrder = (short)configured.SortOrder;
                isChanged = true;
            }

            if (isChanged)
            {
                changed++;
            }
            else
            {
                unchanged++;
            }
        }

        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        database.ChangeTracker.Clear();
        return new TableCounts("rarities", added, changed, unchanged);
    }

    /// <summary>
    /// Upserts one top-level <c>item_categories</c> row per first card type that occurs in the list. A new row gets its slug
    /// (which is also its path) from <see cref="ISlugAllocator"/>; an existing row is found by name and left as it is.
    /// </summary>
    private async Task<TableCounts> ImportCategoriesAsync(short gameIdentifier, IReadOnlyList<PilotCard> cards, CancellationToken cancellationToken)
    {
        var categoryNames = MagicTheGatheringCardTypes.CategoryNames
            .Where(name => cards.Any(card => string.Equals(MagicTheGatheringCardTypes.GetCategoryName(card.TypeLine), name, StringComparison.Ordinal)))
            .ToList();

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var classIdentifier = await ReadItemClassIdentifierAsync(gameIdentifier, cancellationToken);
        var existing = await database.Set<ItemCategory>()
            .Where(category => category.GameIdentifier == gameIdentifier && category.ParentCategoryIdentifier == null)
            .ToListAsync(cancellationToken);
        var existingByName = existing.ToDictionary(category => category.Name, StringComparer.Ordinal);
        var nextSortOrder = existing.Count == 0 ? 0 : existing.Max(category => category.SortOrder) + 1;
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        var inserted = new List<ItemCategory>();
        foreach (var name in categoryNames.Where(name => !existingByName.ContainsKey(name)))
        {
            var category = new ItemCategory
            {
                GameIdentifier = gameIdentifier,
                ItemClassIdentifier = classIdentifier,
                Path = PlaceholderSlugPrefix + inserted.Count.ToString(CultureInfo.InvariantCulture),
                Slug = PlaceholderSlugPrefix + inserted.Count.ToString(CultureInfo.InvariantCulture),
                Name = name,
                ItemCount = 0,
                SortOrder = (short)nextSortOrder++,
                CreatedAtUtc = nowUtc,
            };
            database.Set<ItemCategory>().Add(category);
            inserted.Add(category);
        }

        await database.SaveChangesAsync(cancellationToken);
        foreach (var category in inserted)
        {
            var slug = await slugAllocator.AllocateAsync(
                ScopeKeys.ForCategories(gameIdentifier, null), category.Name, CategoryEntityType, category.Identifier, cancellationToken);
            category.Slug = slug.Value;
            category.Path = slug.Value;
        }

        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        database.ChangeTracker.Clear();
        return new TableCounts("item_categories", inserted.Count, 0, categoryNames.Count - inserted.Count);
    }

    private async Task<short> ReadItemClassIdentifierAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        var classKey = options.Value.ItemClassKey;
        var identifiers = await database.Set<ItemClass>()
            .AsNoTracking()
            .Where(itemClass => itemClass.GameIdentifier == gameIdentifier && itemClass.ClassKey == classKey)
            .Select(itemClass => itemClass.Identifier)
            .ToListAsync(cancellationToken);
        return identifiers.Count == 1
            ? identifiers[0]
            : throw new CatalogueImportException($"The game has no item_classes row with the class key '{classKey}' (CatalogueImport:MagicTheGathering:ItemClassKey).");
    }

    private async Task<References> ReadReferencesAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        var classIdentifier = await ReadItemClassIdentifierAsync(gameIdentifier, cancellationToken);
        var categories = await database.Set<ItemCategory>()
            .AsNoTracking()
            .Where(category => category.GameIdentifier == gameIdentifier && category.ParentCategoryIdentifier == null)
            .ToDictionaryAsync(category => category.Name, category => category.Identifier, StringComparer.Ordinal, cancellationToken);
        var rarities = await database.Set<Rarity>()
            .AsNoTracking()
            .Where(rarity => rarity.GameIdentifier == gameIdentifier)
            .ToDictionaryAsync(rarity => rarity.RarityKey, rarity => rarity.Identifier, StringComparer.Ordinal, cancellationToken);
        return new References(classIdentifier, categories, rarities);
    }

    private async Task<IReadOnlyList<TableCounts>> WriteBatchAsync(
        IReadOnlyList<PilotCard> batch,
        References references,
        short marketplaceIdentifier,
        CatalogueImportContext context,
        CancellationToken cancellationToken)
    {
        var gameIdentifier = context.GameIdentifier;
        var sourceKeys = batch.Select(card => card.OracleIdentifier).ToList();

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        // Read without the entity: the MySQL provider cannot read a DATE column into DateOnly.
        var existing = await database.Set<Item>()
            .AsNoTracking()
            .Where(item => item.GameIdentifier == gameIdentifier && sourceKeys.Contains(item.SourceKey))
            .Select(item => new StoredItem
            {
                Identifier = item.Identifier,
                SourceKey = item.SourceKey,
                CategoryIdentifier = item.CategoryIdentifier,
                RarityIdentifier = item.RarityIdentifier,
                Name = item.Name,
                DefaultVariantIdentifier = item.DefaultVariantIdentifier,
                AttributesJson = item.AttributesJson,
                ImageSourceUrl = item.ImageSourceUrl,
            })
            .ToDictionaryAsync(item => item.SourceKey, StringComparer.Ordinal, cancellationToken);

        int itemsAdded = 0, itemsChanged = 0, itemsUnchanged = 0;
        var inserted = new List<(Item Item, PilotCard Card)>();
        var itemUpdates = new List<(StoredItem Stored, PilotCard Card, int? CategoryIdentifier, short? RarityIdentifier, string AttributesJson)>();
        foreach (var card in batch)
        {
            var categoryIdentifier = references.ResolveCategory(card);
            var rarityIdentifier = references.ResolveRarity(card);
            var attributes = new MagicTheGatheringCard(card.OracleIdentifier, card.TypeLine, card.ManaCost, card.Colours);
            var attributesJson = GameAttributeSerializer.Serialize(attributes);

            if (!existing.TryGetValue(card.OracleIdentifier, out var stored))
            {
                var item = new Item
                {
                    GameIdentifier = gameIdentifier,
                    ItemClassIdentifier = references.ItemClassIdentifier,
                    CategoryIdentifier = categoryIdentifier,
                    RarityIdentifier = rarityIdentifier,
                    SourceKey = card.OracleIdentifier,
                    Name = card.Name,
                    Slug = PlaceholderSlugPrefix + inserted.Count.ToString(CultureInfo.InvariantCulture),
                    ImageSourceUrl = PictureAddress(card),
                    Status = ItemStatus.Active,
                    AttributesJson = attributesJson,
                    UpdatedAtUtc = context.NowUtc,
                    CreatedAtUtc = context.NowUtc,
                };
                database.Set<Item>().Add(item);
                inserted.Add((item, card));
                itemsAdded++;
            }
            else if (stored.CategoryIdentifier != categoryIdentifier
                || stored.RarityIdentifier != rarityIdentifier
                || !string.Equals(stored.Name, card.Name, StringComparison.Ordinal)
                || !string.Equals(stored.ImageSourceUrl, PictureAddress(card), StringComparison.Ordinal)
                || !Equals(GameAttributeSerializer.Deserialize<MagicTheGatheringCard>(stored.AttributesJson), attributes))
            {
                itemUpdates.Add((stored, card, categoryIdentifier, rarityIdentifier, attributesJson));
                itemsChanged++;
            }
            else
            {
                itemsUnchanged++;
            }
        }

        await database.SaveChangesAsync(cancellationToken);

        // In the order of the list, so a collision gives -2 to the later card (data model section 4).
        foreach (var (item, card) in inserted)
        {
            var slug = await slugAllocator.AllocateAsync(
                ScopeKeys.ForItems(gameIdentifier), card.Name, ItemEntityType, item.Identifier, cancellationToken);
            item.Slug = slug.Value;
        }

        await database.SaveChangesAsync(cancellationToken);

        foreach (var (stored, card, categoryIdentifier, rarityIdentifier, attributesJson) in itemUpdates)
        {
            var identifier = stored.Identifier;
            await database.Set<Item>()
                .Where(item => item.Identifier == identifier)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.Name, card.Name)
                        .SetProperty(item => item.CategoryIdentifier, categoryIdentifier)
                        .SetProperty(item => item.RarityIdentifier, rarityIdentifier)
                        .SetProperty(item => item.AttributesJson, attributesJson)
                        .SetProperty(item => item.ImageSourceUrl, PictureAddress(card))
                        .SetProperty(item => item.UpdatedAtUtc, context.NowUtc),
                    cancellationToken);
        }

        var itemIdentifierBySourceKey = existing.ToDictionary(entry => entry.Key, entry => entry.Value.Identifier, StringComparer.Ordinal);
        foreach (var (item, card) in inserted)
        {
            itemIdentifierBySourceKey[card.OracleIdentifier] = item.Identifier;
        }

        var (variantCounts, variantIdentifierByItem) = await WriteVariantsAsync(batch, itemIdentifierBySourceKey, context, cancellationToken);

        var itemsWithoutDefault = existing.Values
            .Where(stored => stored.DefaultVariantIdentifier is null)
            .Select(stored => stored.Identifier)
            .Concat(inserted.Select(entry => entry.Item.Identifier))
            .ToList();
        foreach (var itemIdentifier in itemsWithoutDefault)
        {
            var variantIdentifier = variantIdentifierByItem[itemIdentifier];
            await database.Set<Item>()
                .Where(item => item.Identifier == itemIdentifier && item.DefaultVariantIdentifier == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.DefaultVariantIdentifier, variantIdentifier), cancellationToken);
        }

        var mappingCounts = await WriteMappingsAsync(batch, variantIdentifierByItem, itemIdentifierBySourceKey, marketplaceIdentifier, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        database.ChangeTracker.Clear();
        return
        [
            new TableCounts("items", itemsAdded, itemsChanged, itemsUnchanged),
            variantCounts,
            mappingCounts,
        ];
    }

    private string PictureAddress(PilotCard card) => string.Format(
        CultureInfo.InvariantCulture, options.Value.PictureAddressPattern, card.ScryfallIdentifier[0], card.ScryfallIdentifier[1], card.ScryfallIdentifier);

    /// <summary>Upserts the one <c>standard</c> variant of each item by <c>(item_identifier, slug)</c>; returns the variant identifier of each item.</summary>
    private async Task<(TableCounts Counts, Dictionary<int, int> VariantIdentifierByItem)> WriteVariantsAsync(
        IReadOnlyList<PilotCard> batch,
        Dictionary<string, int> itemIdentifierBySourceKey,
        CatalogueImportContext context,
        CancellationToken cancellationToken)
    {
        var itemIdentifiers = itemIdentifierBySourceKey.Values.ToList();
        var storedVariants = await database.Set<ItemVariant>()
            .Where(variant => itemIdentifiers.Contains(variant.ItemIdentifier))
            .ToListAsync(cancellationToken);
        var variantByItem = storedVariants
            .Where(variant => variant.MarketHashName is null)
            .GroupBy(variant => variant.ItemIdentifier)
            .ToDictionary(group => group.Key, group => group.OrderBy(variant => variant.SortOrder).ThenBy(variant => variant.Identifier).First());

        int added = 0, changed = 0, unchanged = 0;
        var inserted = new List<ItemVariant>();
        foreach (var card in batch)
        {
            var itemIdentifier = itemIdentifierBySourceKey[card.OracleIdentifier];
            var attributes = new MagicTheGatheringPrinting(card.ScryfallIdentifier, card.SetCode, card.SetName, card.CollectorNumber, MagicTheGatheringFinish.NonFoil, card.TcgplayerProductIdentifier);
            if (!variantByItem.TryGetValue(itemIdentifier, out var variant))
            {
                variant = new ItemVariant
                {
                    ItemIdentifier = itemIdentifier,
                    GameIdentifier = context.GameIdentifier,
                    MarketHashName = null,
                    Slug = PlaceholderSlugPrefix,
                    Label = StandardVariantName,
                    SortOrder = 0,
                    Status = ItemStatus.Active,
                    AttributesJson = GameAttributeSerializer.Serialize(attributes),
                    CreatedAtUtc = context.NowUtc,
                };
                database.Set<ItemVariant>().Add(variant);
                variantByItem[itemIdentifier] = variant;
                inserted.Add(variant);
                added++;
            }
            else if (!Equals(GameAttributeSerializer.Deserialize<MagicTheGatheringPrinting>(variant.AttributesJson), attributes))
            {
                variant.AttributesJson = GameAttributeSerializer.Serialize(attributes);
                changed++;
            }
            else
            {
                unchanged++;
            }
        }

        await database.SaveChangesAsync(cancellationToken);
        foreach (var variant in inserted)
        {
            var slug = await slugAllocator.AllocateAsync(
                ScopeKeys.ForVariants(variant.ItemIdentifier), StandardVariantName, VariantEntityType, variant.Identifier, cancellationToken);
            variant.Slug = slug.Value;
        }

        await database.SaveChangesAsync(cancellationToken);
        return (
            new TableCounts("item_variants", added, changed, unchanged),
            variantByItem.ToDictionary(entry => entry.Key, entry => entry.Value.Identifier));
    }

    /// <summary>Upserts <c>marketplace_variant_mappings</c> by <c>(marketplace_identifier, external_item_identifier)</c> with the Scryfall card identifier.</summary>
    private async Task<TableCounts> WriteMappingsAsync(
        IReadOnlyList<PilotCard> batch,
        Dictionary<int, int> variantIdentifierByItem,
        Dictionary<string, int> itemIdentifierBySourceKey,
        short marketplaceIdentifier,
        CancellationToken cancellationToken)
    {
        var externalIdentifiers = batch.Select(card => card.ScryfallIdentifier).ToList();
        var existing = (await database.Set<MarketplaceVariantMapping>()
            .AsNoTracking()
            .Where(mapping => mapping.MarketplaceIdentifier == marketplaceIdentifier && externalIdentifiers.Contains(mapping.ExternalItemIdentifier))
            .Select(mapping => mapping.ExternalItemIdentifier)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.Ordinal);

        int added = 0, unchanged = 0;
        foreach (var card in batch)
        {
            if (existing.Contains(card.ScryfallIdentifier))
            {
                unchanged++;
                continue;
            }

            database.Set<MarketplaceVariantMapping>().Add(new MarketplaceVariantMapping
            {
                MarketplaceIdentifier = marketplaceIdentifier,
                ExternalItemIdentifier = card.ScryfallIdentifier,
                VariantIdentifier = variantIdentifierByItem[itemIdentifierBySourceKey[card.OracleIdentifier]],
            });
            added++;
        }

        await database.SaveChangesAsync(cancellationToken);
        return new TableCounts("marketplace_variant_mappings", added, 0, unchanged);
    }

    /// <summary>Sets <c>item_count</c> of every top-level category of the game to its number of items, touching only rows whose count differs.</summary>
    private async Task<TableCounts> RefreshItemCountsAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        var counts = await database.Set<Item>()
            .AsNoTracking()
            .Where(item => item.GameIdentifier == gameIdentifier && item.CategoryIdentifier != null)
            .GroupBy(item => item.CategoryIdentifier!.Value)
            .Select(group => new { CategoryIdentifier = group.Key, Count = group.Count() })
            .ToDictionaryAsync(entry => entry.CategoryIdentifier, entry => entry.Count, cancellationToken);

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var categories = await database.Set<ItemCategory>()
            .Where(category => category.GameIdentifier == gameIdentifier)
            .ToListAsync(cancellationToken);
        var changed = 0;
        foreach (var category in categories.Where(category => category.ItemCount != counts.GetValueOrDefault(category.Identifier)))
        {
            category.ItemCount = counts.GetValueOrDefault(category.Identifier);
            changed++;
        }

        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        database.ChangeTracker.Clear();
        return new TableCounts("item_categories.item_count", 0, changed, categories.Count - changed);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: {TableName} {Added} added, {Changed} changed, {Unchanged} unchanged.")]
    private partial void LogCounts(string jobName, string tableName, int added, int changed, int unchanged);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Rarity {RarityKey} is not listed in CatalogueImport:MagicTheGathering:Rarities; the cards of that rarity get no rarity.")]
    private static partial void LogUnconfiguredRarity(ILogger logger, string rarityKey);

    private sealed record References(short ItemClassIdentifier, Dictionary<string, int> CategoryIdentifiers, Dictionary<string, short> RarityIdentifiers)
    {
        /// <summary>The top-level category of the card's first type, or null when that type has none.</summary>
        public int? ResolveCategory(PilotCard card) =>
            MagicTheGatheringCardTypes.GetCategoryName(card.TypeLine) is { } name && CategoryIdentifiers.TryGetValue(name, out var identifier)
                ? identifier
                : null;

        /// <summary>The rarity row of the card's rarity key, or null when the key is not configured.</summary>
        public short? ResolveRarity(PilotCard card) =>
            RarityIdentifiers.TryGetValue(card.Rarity, out var identifier) ? identifier : null;
    }

    private sealed class StoredItem
    {
        public int Identifier { get; init; }

        public string SourceKey { get; init; } = string.Empty;

        public int? CategoryIdentifier { get; init; }

        public short? RarityIdentifier { get; init; }

        public string Name { get; init; } = string.Empty;

        public int? DefaultVariantIdentifier { get; init; }

        public string? AttributesJson { get; init; }

        public string? ImageSourceUrl { get; init; }
    }
}
