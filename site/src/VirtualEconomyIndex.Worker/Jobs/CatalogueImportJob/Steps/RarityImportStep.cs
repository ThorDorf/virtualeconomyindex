using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>
/// Step 100: upserts <c>rarities</c> by <c>(game_identifier, rarity_key)</c>. The name comes from the snapshot; colour and
/// sort order come from <c>CatalogueImport:Rarities</c>, because the snapshot carries neither.
/// </summary>
public sealed partial class RarityImportStep(
    VirtualEconomyIndexDbContext database,
    CatalogueImportPlanProvider planProvider,
    IOptions<CatalogueImportJobOptions> options,
    ILogger<RarityImportStep> logger) : ICatalogueImportStep
{
    public const int StepOrder = 100;

    public const string TableName = "rarities";

    public int Order => StepOrder;

    public async Task<CatalogueImportCounts> ExecuteAsync(
        CounterStrike2CatalogueSnapshot snapshot,
        CatalogueImportContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var plan = await planProvider.GetPlanAsync(snapshot, context.GameIdentifier, cancellationToken);
        var settings = options.Value;

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var existing = await database.Set<Rarity>()
            .Where(rarity => rarity.GameIdentifier == context.GameIdentifier)
            .ToDictionaryAsync(rarity => rarity.RarityKey, StringComparer.Ordinal, cancellationToken);

        int added = 0, changed = 0, unchanged = 0;
        foreach (var planned in plan.Rarities)
        {
            string colourHex;
            short sortOrder;
            if (settings.Rarities.TryGetValue(planned.RarityKey, out var configured))
            {
                colourHex = configured.ColourHex;
                sortOrder = (short)configured.SortOrder;
            }
            else
            {
                LogUnconfiguredRarity(logger, planned.RarityKey);
                colourHex = settings.UnknownRarityColourHex;
                sortOrder = (short)settings.UnknownRaritySortOrder;
            }

            if (!existing.TryGetValue(planned.RarityKey, out var rarity))
            {
                database.Set<Rarity>().Add(new Rarity
                {
                    GameIdentifier = context.GameIdentifier,
                    RarityKey = planned.RarityKey,
                    Name = planned.Name,
                    ColourHex = colourHex,
                    SortOrder = sortOrder,
                    CreatedAtUtc = context.NowUtc,
                });
                added++;
                continue;
            }

            var isChanged = false;
            if (!string.Equals(rarity.Name, planned.Name, StringComparison.Ordinal))
            {
                rarity.Name = planned.Name;
                isChanged = true;
            }

            if (!string.Equals(rarity.ColourHex, colourHex, StringComparison.Ordinal))
            {
                rarity.ColourHex = colourHex;
                isChanged = true;
            }

            if (rarity.SortOrder != sortOrder)
            {
                rarity.SortOrder = sortOrder;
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "Rarity {RarityKey} is not listed in CatalogueImport:Rarities; it gets the unknown-rarity colour and sort order.")]
    private static partial void LogUnconfiguredRarity(ILogger logger, string rarityKey);
}
