using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>
/// Step 200: upserts <c>item_categories</c> by <c>(game_identifier, path)</c>: the source's weapon categories with one
/// child per weapon (<c>rifles</c>, <c>rifles/ak-47</c>) and one top-level category per simple class. Slugs come from
/// <see cref="VirtualEconomyIndex.Domain.Slugs.SlugGenerator"/> (in <see cref="CatalogueImportPlanBuilder"/>) and are
/// registered in <c>slugs</c> (scope <c>game:&lt;n&gt;:category:&lt;parent or root&gt;</c>) when the row is created.
/// An existing row keeps its path, slug, parent and sort order; only its name and class are brought up to date.
/// </summary>
public sealed class CategoryImportStep(
    VirtualEconomyIndexDbContext database,
    CatalogueImportPlanProvider planProvider) : ICatalogueImportStep
{
    public const int StepOrder = 200;

    public const string TableName = "item_categories";

    public const string EntityType = "ItemCategory";

    public int Order => StepOrder;

    public async Task<CatalogueImportCounts> ExecuteAsync(
        CounterStrike2CatalogueSnapshot snapshot,
        CatalogueImportContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var plan = await planProvider.GetPlanAsync(snapshot, context.GameIdentifier, cancellationToken);
        var gameIdentifier = context.GameIdentifier;

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var classIdentifiers = await database.Set<ItemClass>()
            .AsNoTracking()
            .Where(itemClass => itemClass.GameIdentifier == gameIdentifier)
            .ToDictionaryAsync(itemClass => itemClass.ClassKey, itemClass => itemClass.Identifier, StringComparer.Ordinal, cancellationToken);
        var existing = await database.Set<ItemCategory>()
            .Where(category => category.GameIdentifier == gameIdentifier)
            .ToDictionaryAsync(category => category.Path, StringComparer.Ordinal, cancellationToken);
        var nextSortOrder = existing.Count == 0 ? 0 : existing.Values.Max(category => category.SortOrder) + 1;

        int added = 0, changed = 0, unchanged = 0;
        foreach (var planned in plan.Categories)
        {
            short? classIdentifier = planned.ItemClassKey is not null && classIdentifiers.TryGetValue(planned.ItemClassKey, out var found)
                ? found
                : null;

            if (!existing.TryGetValue(planned.Path, out var category))
            {
                var parent = planned.ParentPath is null ? null : existing[planned.ParentPath];
                category = new ItemCategory
                {
                    GameIdentifier = gameIdentifier,
                    ParentCategoryIdentifier = parent?.Identifier,
                    ItemClassIdentifier = classIdentifier,
                    Path = planned.Path,
                    Slug = planned.Slug,
                    Name = planned.Name,
                    ItemCount = 0,
                    SortOrder = (short)nextSortOrder++,
                    CreatedAtUtc = context.NowUtc,
                };
                database.Set<ItemCategory>().Add(category);

                // The identifier is needed for the slug registry and for the children that follow.
                await database.SaveChangesAsync(cancellationToken);
                database.Set<SlugRecord>().Add(new SlugRecord
                {
                    CreatedAtUtc = context.NowUtc,
                    ScopeKey = ScopeKeys.ForCategories(gameIdentifier, parent?.Identifier),
                    Slug = planned.Slug,
                    EntityType = EntityType,
                    EntityIdentifier = category.Identifier,
                    IsCurrent = true,
                });
                existing.Add(planned.Path, category);
                added++;
                continue;
            }

            var isChanged = false;
            if (!string.Equals(category.Name, planned.Name, StringComparison.Ordinal))
            {
                category.Name = planned.Name;
                isChanged = true;
            }

            if (category.ItemClassIdentifier != classIdentifier)
            {
                category.ItemClassIdentifier = classIdentifier;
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
        return new CatalogueImportCounts(TableName, added, changed, unchanged);
    }
}
