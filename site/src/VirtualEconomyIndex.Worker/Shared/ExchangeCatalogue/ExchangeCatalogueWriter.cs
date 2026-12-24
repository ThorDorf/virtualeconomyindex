using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.ExchangeCatalogue;

/// <summary>
/// Creates and updates the catalogue of a game whose items trade on its own exchange, from any source: the categories, then per
/// item its variants and their identifiers at the exchange. Never deletes a row and never changes a slug (decision URL-5). A
/// variant the list gains later is added to its stored item.
/// </summary>
public sealed class ExchangeCatalogueWriter(
    VirtualEconomyIndexDbContext database,
    ISlugAllocator slugAllocator,
    ICacheInvalidationEventWriter cacheInvalidationEventWriter,
    TimeProvider timeProvider)
{
    private const string ItemEntityType = "Item";
    private const string CategoryEntityType = "ItemCategory";
    private const string VariantEntityType = "ItemVariant";

    /// <summary>Starts the placeholder of a new row's slug; a generated slug never contains it (data model section 4, rule 4).</summary>
    private const string PlaceholderSlugPrefix = "~";

    /// <summary>Fails the step, before the source is asked, until the game and every exchange exist: a finished run would wait a week.</summary>
    public async Task EnsureReadyAsync(ExchangeCatalogueTarget target, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);
        await ReadPlaceAsync(target, cancellationToken);
    }

    /// <summary>Writes the items until the deadline of the step; a longer list continues with the next step.</summary>
    public async Task<JobStepResult> WriteAsync(
        ExchangeCatalogueTarget target,
        IReadOnlyList<ExchangeCatalogueItem> items,
        JobStepContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(context);
        var place = await ReadPlaceAsync(target, cancellationToken);

        // A list with a key twice would break the unique keys; the first row wins.
        items = [.. items.DistinctBy(item => item.SourceKey, StringComparer.Ordinal)];
        var categories = await ImportCategoriesAsync(target, place, cancellationToken);
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var importContext = new CatalogueImportContext(place.Game, false, nowUtc)
        {
            FirstBatchIndex = int.TryParse(context.SavedState, NumberStyles.None, CultureInfo.InvariantCulture, out var saved) ? saved : 0,
            DeadlineUtc = context.DeadlineUtc,
        };

        int added = 0, changed = 0;
        var nextBatchIndex = await CatalogueImportBatches.RunAsync(items, target.BatchSize, importContext, timeProvider, async batch =>
        {
            var counts = await WriteBatchAsync(batch, place, categories, nowUtc, cancellationToken);
            added += counts.Added;
            changed += counts.Changed;
        });

        await RefreshItemCountsAsync(place.Game, cancellationToken);
        if (added > 0)
        {
            await cacheInvalidationEventWriter.WriteAsync([CacheTags.Catalogue(place.Game)], purgesEdge: true, cancellationToken);
        }

        var summary = string.Create(CultureInfo.InvariantCulture, $"{items.Count} items listed, {added} added, {changed} changed.");
        return nextBatchIndex is { } next
            ? JobStepResult.Continue(next.ToString(CultureInfo.InvariantCulture), added + changed, 0, items.Count - (next * target.BatchSize), summary)
            : JobStepResult.Completed(added + changed, 0, summary);
    }

    private async Task<Place> ReadPlaceAsync(ExchangeCatalogueTarget target, CancellationToken cancellationToken)
    {
        var gameIdentifier = await database.Set<Game>().Where(game => game.Slug == target.GameSlug)
            .Select(game => (short?)game.Identifier).SingleOrDefaultAsync(cancellationToken);
        var slugs = target.MarketplaceSlugs.ToList();
        var exchanges = await database.Set<Marketplace>().Where(marketplace => slugs.Contains(marketplace.Slug))
            .Select(marketplace => marketplace.Identifier).ToListAsync(cancellationToken);
        if (gameIdentifier is not { } game || exchanges.Count < slugs.Count)
        {
            throw new CatalogueImportException($"The game {target.GameSlug} or its exchange does not exist yet; the next call tries again.");
        }

        var classIdentifier = await database.Set<ItemClass>()
            .Where(itemClass => itemClass.GameIdentifier == game && itemClass.ClassKey == target.ItemClassKey)
            .Select(itemClass => (short?)itemClass.Identifier)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new CatalogueImportException($"The game {target.GameSlug} has no item_classes row with the class key '{target.ItemClassKey}'.");
        return new Place(game, classIdentifier, exchanges, target.PictureAddressPattern);
    }

    /// <summary>Creates the missing categories; returns the identifier of each by name.</summary>
    private async Task<Dictionary<string, int>> ImportCategoriesAsync(ExchangeCatalogueTarget target, Place place, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var categories = await database.Set<ItemCategory>()
            .Where(category => category.GameIdentifier == place.Game && category.ParentCategoryIdentifier == null)
            .ToDictionaryAsync(category => category.Name, StringComparer.Ordinal, cancellationToken);
        for (var index = 0; index < target.CategoryNames.Count; index++)
        {
            var name = target.CategoryNames[index];
            if (categories.TryGetValue(name, out var known))
            {
                known.SortOrder = (short)index;
                continue;
            }

            var category = new ItemCategory
            {
                GameIdentifier = place.Game,
                ItemClassIdentifier = place.ItemClass,
                Path = PlaceholderSlugPrefix,
                Slug = PlaceholderSlugPrefix,
                Name = name,
                SortOrder = (short)index,
                CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime,
            };
            database.Set<ItemCategory>().Add(category);
            await database.SaveChangesAsync(cancellationToken);
            var slug = await slugAllocator.AllocateAsync(ScopeKeys.ForCategories(place.Game, null), name, CategoryEntityType, category.Identifier, cancellationToken);
            category.Slug = slug.Value;
            category.Path = slug.Value;
            await database.SaveChangesAsync(cancellationToken);
            categories.Add(name, category);
        }

        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        database.ChangeTracker.Clear();
        return categories.ToDictionary(entry => entry.Key, entry => entry.Value.Identifier, StringComparer.Ordinal);
    }

    private async Task<(int Added, int Changed)> WriteBatchAsync(
        IReadOnlyList<ExchangeCatalogueItem> batch,
        Place place,
        Dictionary<string, int> categories,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var sourceKeys = batch.Select(entry => entry.SourceKey).ToList();
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        // Read without the entity: the MySQL provider cannot read a DATE column into DateOnly.
        var stored = await database.Set<Item>()
            .Where(item => item.GameIdentifier == place.Game && sourceKeys.Contains(item.SourceKey))
            .Select(item => new { item.Identifier, item.SourceKey, item.Name, item.CategoryIdentifier, item.ImageSourceUrl, item.AttributesJson })
            .ToDictionaryAsync(item => item.SourceKey, StringComparer.Ordinal, cancellationToken);

        var externalItemIdentifiers = batch.SelectMany(entry => entry.Variants).Select(variant => variant.ExternalItemIdentifier).ToList();
        var firstExchange = place.Exchanges[0];
        var mapped = (await database.Set<MarketplaceVariantMapping>()
            .Where(mapping => mapping.MarketplaceIdentifier == firstExchange && externalItemIdentifiers.Contains(mapping.ExternalItemIdentifier))
            .Select(mapping => mapping.ExternalItemIdentifier)
            .ToListAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);

        var added = new List<(Item Item, IReadOnlyList<(ItemVariant Variant, string ExternalItemIdentifier)> Variants)>();
        var changedCount = 0;
        foreach (var entry in batch.Where(entry => stored.ContainsKey(entry.SourceKey)))
        {
            foreach (var variant in entry.Variants.Where(variant => !mapped.Contains(variant.ExternalItemIdentifier)))
            {
                await AddVariantToStoredItemAsync(stored[entry.SourceKey].Identifier, variant, isMain: variant == entry.Variants[0], place, nowUtc, cancellationToken);
            }
        }

        foreach (var entry in batch)
        {
            int? category = categories[entry.CategoryName];
            var picture = entry.Picture is null ? null : place.PictureAddressPattern?.Replace("{0}", entry.Picture, StringComparison.Ordinal);
            if (!stored.TryGetValue(entry.SourceKey, out var current))
            {
                var item = new Item
                {
                    GameIdentifier = place.Game,
                    ItemClassIdentifier = place.ItemClass,
                    CategoryIdentifier = category,
                    SourceKey = entry.SourceKey,
                    Name = entry.Name,
                    Slug = PlaceholderSlugPrefix + entry.SourceKey,
                    ImageSourceUrl = picture,
                    Status = ItemStatus.Active,
                    AttributesJson = entry.AttributesJson,
                    UpdatedAtUtc = nowUtc,
                    CreatedAtUtc = nowUtc,
                };
                database.Set<Item>().Add(item);
                added.Add((item, [.. entry.Variants.Select((variant, index) => (
                    new ItemVariant
                    {
                        GameIdentifier = place.Game,
                        MarketHashName = null,
                        Slug = PlaceholderSlugPrefix + index.ToString(CultureInfo.InvariantCulture),
                        Label = variant.Label,
                        AttributesJson = variant.AttributesJson,
                        Status = ItemStatus.Active,
                        CreatedAtUtc = nowUtc,
                    },
                    variant.ExternalItemIdentifier))]));
            }
            else if (!string.Equals(current.Name, entry.Name, StringComparison.Ordinal)
                || current.CategoryIdentifier != category
                || (picture is not null && !string.Equals(current.ImageSourceUrl, picture, StringComparison.Ordinal))
                || !JsonNode.DeepEquals(Parse(current.AttributesJson), Parse(entry.AttributesJson)))
            {
                await database.Set<Item>()
                    .Where(item => item.Identifier == current.Identifier)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(item => item.Name, entry.Name)
                            .SetProperty(item => item.CategoryIdentifier, category)
                            .SetProperty(item => item.ImageSourceUrl, item => picture ?? item.ImageSourceUrl)
                            .SetProperty(item => item.AttributesJson, entry.AttributesJson)
                            .SetProperty(item => item.UpdatedAtUtc, nowUtc),
                        cancellationToken);
                changedCount++;
            }
        }

        if (added.Count > 0)
        {
            await AddVariantsAsync(added, place, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        database.ChangeTracker.Clear();
        return (added.Count, changedCount);
    }

    /// <summary>A variant the list did not have when its item was created, such as a finish that had no price that day.</summary>
    private async Task AddVariantToStoredItemAsync(
        int item, ExchangeCatalogueVariant entry, bool isMain, Place place, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var variant = new ItemVariant
        {
            ItemIdentifier = item,
            GameIdentifier = place.Game,
            MarketHashName = null,
            Slug = PlaceholderSlugPrefix,
            Label = entry.Label,
            AttributesJson = entry.AttributesJson,
            Status = ItemStatus.Active,
            CreatedAtUtc = nowUtc,
        };
        database.Set<ItemVariant>().Add(variant);
        await database.SaveChangesAsync(cancellationToken);
        variant.Slug = (await slugAllocator.AllocateAsync(ScopeKeys.ForVariants(item), variant.Label, VariantEntityType, variant.Identifier, cancellationToken)).Value;
        foreach (var exchange in place.Exchanges)
        {
            database.Set<MarketplaceVariantMapping>().Add(new MarketplaceVariantMapping
            {
                MarketplaceIdentifier = exchange,
                ExternalItemIdentifier = entry.ExternalItemIdentifier,
                VariantIdentifier = variant.Identifier,
            });
        }

        await database.SaveChangesAsync(cancellationToken);
        if (isMain)
        {
            await database.Set<Item>()
                .Where(candidate => candidate.Identifier == item)
                .ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.DefaultVariantIdentifier, variant.Identifier), cancellationToken);
        }
    }

    private async Task AddVariantsAsync(
        IReadOnlyList<(Item Item, IReadOnlyList<(ItemVariant Variant, string ExternalItemIdentifier)> Variants)> added,
        Place place,
        CancellationToken cancellationToken)
    {
        await database.SaveChangesAsync(cancellationToken);
        foreach (var (item, variants) in added)
        {
            foreach (var (variant, _) in variants)
            {
                variant.ItemIdentifier = item.Identifier;
                database.Set<ItemVariant>().Add(variant);
            }
        }

        await database.SaveChangesAsync(cancellationToken);
        foreach (var (item, variants) in added)
        {
            // In the order of the list, so a repeated name gives -2 to the later item (data model section 4).
            item.Slug = (await slugAllocator.AllocateAsync(ScopeKeys.ForItems(place.Game), item.Name, ItemEntityType, item.Identifier, cancellationToken)).Value;
            item.DefaultVariantIdentifier = variants[0].Variant.Identifier;
            foreach (var (variant, externalItemIdentifier) in variants)
            {
                variant.Slug = (await slugAllocator.AllocateAsync(ScopeKeys.ForVariants(item.Identifier), variant.Label, VariantEntityType, variant.Identifier, cancellationToken)).Value;
                foreach (var exchange in place.Exchanges)
                {
                    database.Set<MarketplaceVariantMapping>().Add(new MarketplaceVariantMapping
                    {
                        MarketplaceIdentifier = exchange,
                        ExternalItemIdentifier = externalItemIdentifier,
                        VariantIdentifier = variant.Identifier,
                    });
                }
            }
        }

        await database.SaveChangesAsync(cancellationToken);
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

    /// <summary>MySQL stores JSON in its own order and spacing, so texts are compared by content.</summary>
    private static JsonNode? Parse(string? json) => json is null ? null : JsonNode.Parse(json);

    private sealed record Place(short Game, short ItemClass, IReadOnlyList<short> Exchanges, string? PictureAddressPattern);
}
