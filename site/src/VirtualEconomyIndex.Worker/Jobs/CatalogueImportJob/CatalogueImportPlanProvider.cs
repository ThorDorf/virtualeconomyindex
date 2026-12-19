using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>
/// Builds the <see cref="CatalogueImportPlan"/> of a snapshot once per dependency-injection scope (one job step), so the
/// import steps share it. Reads the game's <c>item_classes</c> for the names of the simple class categories.
/// </summary>
public sealed class CatalogueImportPlanProvider(
    VirtualEconomyIndexDbContext context,
    IOptions<CatalogueImportJobOptions> options)
{
    private CounterStrike2CatalogueSnapshot? plannedSnapshot;
    private short plannedGameIdentifier;
    private CatalogueImportPlan? plan;

    public async Task<CatalogueImportPlan> GetPlanAsync(
        CounterStrike2CatalogueSnapshot snapshot,
        short gameIdentifier,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (plan is not null && ReferenceEquals(plannedSnapshot, snapshot) && plannedGameIdentifier == gameIdentifier)
        {
            return plan;
        }

        var pluralNameByClassKey = await context.Set<ItemClass>()
            .AsNoTracking()
            .Where(itemClass => itemClass.GameIdentifier == gameIdentifier)
            .ToDictionaryAsync(itemClass => itemClass.ClassKey, itemClass => itemClass.PluralName, StringComparer.Ordinal, cancellationToken);

        var value = options.Value;
        plan = CatalogueImportPlanBuilder.Build(snapshot, value.KnifeCategorySourceKey, value.GlovesCategorySourceKey, pluralNameByClassKey);
        plannedSnapshot = snapshot;
        plannedGameIdentifier = gameIdentifier;
        return plan;
    }
}
