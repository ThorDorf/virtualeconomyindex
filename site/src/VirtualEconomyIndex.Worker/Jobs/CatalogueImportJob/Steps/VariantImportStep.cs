using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>
/// Step 400: upserts <c>item_variants</c> by <c>(game_identifier, market_hash_name)</c>, or by
/// <c>(item_identifier, slug)</c> when the name is null, in batches of items, each in its own transaction. A new row's
/// slug is registered in <c>slugs</c> (scope <c>item:&lt;n&gt;:variant</c>); an existing row keeps its slug and market
/// hash name, and only its label, sort order and attributes are brought up to date. Sets
/// <c>items.default_variant_identifier</c> where it is null (the normal Field-Tested variant, otherwise the lowest
/// <c>sort_order</c>) and, after the last batch, refreshes <c>item_categories.item_count</c>.
/// </summary>
public sealed class VariantImportStep(
    VirtualEconomyIndexDbContext database,
    CatalogueImportPlanProvider planProvider,
    IOptions<CatalogueImportJobOptions> options,
    TimeProvider timeProvider) : ICatalogueImportStep
{
    public const int StepOrder = 400;

    public const string TableName = "item_variants";

    public const string EntityType = "ItemVariant";

    public int Order => StepOrder;

    public async Task<CatalogueImportCounts> ExecuteAsync(
        CounterStrike2CatalogueSnapshot snapshot,
        CatalogueImportContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var plan = await planProvider.GetPlanAsync(snapshot, context.GameIdentifier, cancellationToken);

        int added = 0, changed = 0, unchanged = 0;
        var nextBatchIndex = await CatalogueImportBatches.RunAsync(
            plan.Items,
            options.Value.BatchSize,
            context,
            timeProvider,
            async batch =>
            {
                var (batchAdded, batchChanged, batchUnchanged) = await WriteBatchAsync(batch, context, cancellationToken);
                added += batchAdded;
                changed += batchChanged;
                unchanged += batchUnchanged;
            });

        if (nextBatchIndex is null)
        {
            await RefreshItemCountsAsync(context.GameIdentifier, cancellationToken);
        }

        return new CatalogueImportCounts(TableName, added, changed, unchanged) { NextBatchIndex = nextBatchIndex };
    }

    /// <summary>
    /// The default variant of an item: the normal (neither StatTrak nor Souvenir) Field-Tested variant, otherwise the
    /// variant with the lowest sort order, the lowest identifier breaking a tie (task ING-020 step 7).
    /// </summary>
    public static int? SelectDefaultVariant(IReadOnlyList<(int Identifier, short SortOrder, CounterStrike2VariantAttributes? Attributes)> variants)
    {
        ArgumentNullException.ThrowIfNull(variants);

        var fieldTested = variants
            .Where(variant => variant.Attributes is { IsStatTrak: false, IsSouvenir: false, Exterior: Exterior.FieldTested })
            .OrderBy(variant => variant.Identifier)
            .Select(variant => (int?)variant.Identifier)
            .FirstOrDefault();
        return fieldTested ?? variants
            .OrderBy(variant => variant.SortOrder)
            .ThenBy(variant => variant.Identifier)
            .Select(variant => (int?)variant.Identifier)
            .FirstOrDefault();
    }

    private async Task<(int Added, int Changed, int Unchanged)> WriteBatchAsync(
        IReadOnlyList<PlannedItem> batch,
        CatalogueImportContext context,
        CancellationToken cancellationToken)
    {
        var gameIdentifier = context.GameIdentifier;
        var sourceKeys = batch.Select(item => item.SourceKey).ToList();
        var marketHashNames = batch.SelectMany(item => item.Variants)
            .Select(variant => variant.MarketHashName)
            .OfType<string>()
            .ToList();

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        var items = await database.Set<Item>()
            .AsNoTracking()
            .Where(item => item.GameIdentifier == gameIdentifier && sourceKeys.Contains(item.SourceKey))
            .Select(item => new { item.Identifier, item.SourceKey, item.DefaultVariantIdentifier })
            .ToDictionaryAsync(item => item.SourceKey, StringComparer.Ordinal, cancellationToken);
        var itemIdentifiers = items.Values.Select(item => item.Identifier).ToList();

        var stored = await database.Set<ItemVariant>()
            .Where(variant => itemIdentifiers.Contains(variant.ItemIdentifier)
                || (variant.GameIdentifier == gameIdentifier && variant.MarketHashName != null && marketHashNames.Contains(variant.MarketHashName)))
            .ToListAsync(cancellationToken);
        var byMarketHashName = stored
            .Where(variant => variant.MarketHashName is not null && variant.GameIdentifier == gameIdentifier)
            .ToDictionary(variant => variant.MarketHashName!, StringComparer.Ordinal);
        var byItemAndSlug = stored.ToDictionary(variant => (variant.ItemIdentifier, variant.Slug));

        var scopeKeys = itemIdentifiers.Select(ScopeKeys.ForVariants).ToList();
        var registeredSlugs = await database.Set<SlugRecord>()
            .AsNoTracking()
            .Where(record => scopeKeys.Contains(record.ScopeKey))
            .Select(record => new { record.ScopeKey, record.Slug })
            .ToListAsync(cancellationToken);
        var usedSlugsByItem = itemIdentifiers.ToDictionary(identifier => identifier, _ => new HashSet<string>(StringComparer.Ordinal));
        foreach (var variant in stored.Where(variant => usedSlugsByItem.ContainsKey(variant.ItemIdentifier)))
        {
            usedSlugsByItem[variant.ItemIdentifier].Add(variant.Slug);
        }

        var itemIdentifierByScope = itemIdentifiers.ToDictionary(ScopeKeys.ForVariants, identifier => identifier, StringComparer.Ordinal);
        foreach (var record in registeredSlugs)
        {
            usedSlugsByItem[itemIdentifierByScope[record.ScopeKey]].Add(record.Slug);
        }

        int added = 0, changed = 0, unchanged = 0;
        var inserted = new List<ItemVariant>();
        foreach (var plannedItem in batch)
        {
            if (!items.TryGetValue(plannedItem.SourceKey, out var item))
            {
                throw new CatalogueImportException($"The item '{plannedItem.SourceKey}' was not imported before its variants.");
            }

            foreach (var planned in plannedItem.Variants)
            {
                var variant = planned.MarketHashName is not null
                    ? byMarketHashName.GetValueOrDefault(planned.MarketHashName)
                    : byItemAndSlug.GetValueOrDefault((item.Identifier, planned.Slug));
                if (variant is null)
                {
                    variant = new ItemVariant
                    {
                        ItemIdentifier = item.Identifier,
                        GameIdentifier = gameIdentifier,
                        MarketHashName = planned.MarketHashName,
                        Slug = CatalogueImportPlanBuilder.MakeUnique(planned.Slug, usedSlugsByItem[item.Identifier]),
                        Label = planned.Label,
                        SortOrder = planned.SortOrder,
                        Status = ItemStatus.Active,
                        AttributesJson = GameAttributeSerializer.Serialize(planned.Attributes),
                        CreatedAtUtc = context.NowUtc,
                    };
                    database.Set<ItemVariant>().Add(variant);
                    byItemAndSlug[(variant.ItemIdentifier, variant.Slug)] = variant;
                    inserted.Add(variant);
                    added++;
                    continue;
                }

                var isChanged = false;
                if (!string.Equals(variant.Label, planned.Label, StringComparison.Ordinal))
                {
                    variant.Label = planned.Label;
                    isChanged = true;
                }

                if (variant.SortOrder != planned.SortOrder)
                {
                    variant.SortOrder = planned.SortOrder;
                    isChanged = true;
                }

                // By value: MySQL stores JSON in its own normal form.
                if (!Equals(GameAttributeSerializer.Deserialize<CounterStrike2VariantAttributes>(variant.AttributesJson), planned.Attributes))
                {
                    variant.AttributesJson = GameAttributeSerializer.Serialize(planned.Attributes);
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
        }

        await database.SaveChangesAsync(cancellationToken);

        foreach (var variant in inserted)
        {
            database.Set<SlugRecord>().Add(new SlugRecord
            {
                CreatedAtUtc = context.NowUtc,
                ScopeKey = ScopeKeys.ForVariants(variant.ItemIdentifier),
                Slug = variant.Slug,
                EntityType = EntityType,
                EntityIdentifier = variant.Identifier,
                IsCurrent = true,
            });
        }

        await database.SaveChangesAsync(cancellationToken);
        await SetDefaultVariantsAsync(
            items.Values.Where(item => item.DefaultVariantIdentifier is null).Select(item => item.Identifier).ToList(),
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        database.ChangeTracker.Clear();
        return (added, changed, unchanged);
    }

    private async Task SetDefaultVariantsAsync(List<int> itemIdentifiers, CancellationToken cancellationToken)
    {
        if (itemIdentifiers.Count == 0)
        {
            return;
        }

        var variants = await database.Set<ItemVariant>()
            .AsNoTracking()
            .Where(variant => itemIdentifiers.Contains(variant.ItemIdentifier))
            .Select(variant => new { variant.Identifier, variant.ItemIdentifier, variant.SortOrder, variant.AttributesJson })
            .ToListAsync(cancellationToken);

        foreach (var group in variants.GroupBy(variant => variant.ItemIdentifier))
        {
            var candidates = group
                .Select(variant => (variant.Identifier, variant.SortOrder, GameAttributeSerializer.Deserialize<CounterStrike2VariantAttributes>(variant.AttributesJson)))
                .ToList();
            if (SelectDefaultVariant(candidates) is not { } defaultVariantIdentifier)
            {
                continue;
            }

            var itemIdentifier = group.Key;
            await database.Set<Item>()
                .Where(item => item.Identifier == itemIdentifier && item.DefaultVariantIdentifier == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.DefaultVariantIdentifier, defaultVariantIdentifier), cancellationToken);
        }
    }

    /// <summary>
    /// Sets <c>item_count</c> of every category of the game to the number of items with a variant in it or in its subcategories,
    /// touching only the rows whose count differs.
    /// </summary>
    private async Task RefreshItemCountsAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        var counts = await database.Set<Item>()
            .AsNoTracking()
            .Where(item => item.GameIdentifier == gameIdentifier && item.CategoryIdentifier != null && item.DefaultVariantIdentifier != null)
            .GroupBy(item => item.CategoryIdentifier!.Value)
            .Select(group => new { CategoryIdentifier = group.Key, Count = group.Count() })
            .ToDictionaryAsync(entry => entry.CategoryIdentifier, entry => entry.Count, cancellationToken);

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var categories = await database.Set<ItemCategory>()
            .Where(category => category.GameIdentifier == gameIdentifier)
            .ToListAsync(cancellationToken);
        var totals = categories.ToDictionary(category => category.Identifier, category => counts.GetValueOrDefault(category.Identifier));
        foreach (var child in categories.Where(category => category.ParentCategoryIdentifier is not null))
        {
            if (totals.ContainsKey(child.ParentCategoryIdentifier!.Value))
            {
                totals[child.ParentCategoryIdentifier.Value] += counts.GetValueOrDefault(child.Identifier);
            }
        }

        foreach (var category in categories.Where(category => category.ItemCount != totals[category.Identifier]))
        {
            category.ItemCount = totals[category.Identifier];
        }

        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        database.ChangeTracker.Clear();
    }
}
