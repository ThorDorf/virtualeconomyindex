using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJobContainers;

/// <summary>
/// Step 500: upserts <c>containers</c> by <c>item_identifier</c>, inserts the missing <c>container_contents</c> rows and,
/// for containers of type <c>Case</c>, upserts <c>container_rarity_odds</c> from <c>ContainerRarityOdds.json</c>. Runs in
/// one transaction. A content row that left the source stays; only the rows of an item whose name another item has the prices
/// of are replaced (<see cref="CatalogueItemLookup"/>). The counts returned are those of
/// <c>containers</c>; the counts of the other two tables are logged.
/// </summary>
public sealed partial class ContainerImportStep(
    VirtualEconomyIndexDbContext database,
    ContainerRarityOddsProvider oddsProvider,
    CatalogueContainerImportLog importLog,
    IOptions<CatalogueContainerImportOptions> options,
    ILogger<ContainerImportStep> logger) : ICatalogueImportStep
{
    public const int StepOrder = 500;

    public const string TableName = "containers";

    private const string RareSpecialTier = "RareSpecial";

    public int Order => StepOrder;

    public async Task<CatalogueImportCounts> ExecuteAsync(
        CounterStrike2CatalogueSnapshot snapshot,
        CatalogueImportContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        var gameIdentifier = context.GameIdentifier;
        var items = await CatalogueItemLookup.ReadAsync(database, gameIdentifier, cancellationToken);
        var planned = snapshot.Containers
            .Where(container => items.ContainsKey(container.SourceKey))
            .GroupBy(container => container.SourceKey, StringComparer.Ordinal)
            .Select(group => group.First())
            .OrderBy(container => container.SourceKey, StringComparer.Ordinal)
            .ToList();
        var skippedCount = snapshot.Containers.Count - planned.Count;
        if (skippedCount > 0)
        {
            LogSkippedContainers(logger, skippedCount);
        }

        var odds = planned.Any(container => container.ContainerType == CatalogueContainerType.Case) ? oddsProvider.Load() : null;
        if (odds is not null)
        {
            await EnsureRareSpecialRarityAsync(gameIdentifier, settings, context.NowUtc, cancellationToken);
        }

        var tierRarities = odds is null ? [] : await ReadTierRaritiesAsync(gameIdentifier, odds, settings, cancellationToken);

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        var existing = await database.Set<Container>()
            .Where(container => container.Item!.GameIdentifier == gameIdentifier)
            .ToDictionaryAsync(container => container.ItemIdentifier, cancellationToken);

        int added = 0, changed = 0, unchanged = 0;
        var inserted = new List<(Container Container, CatalogueContainer Source)>();
        foreach (var source in planned)
        {
            var itemIdentifier = items[source.SourceKey].Identifier;
            var type = Enum.Parse<ContainerType>(source.ContainerType.ToString());
            int? keyItemIdentifier = source.KeySourceKey is not null && items.TryGetValue(source.KeySourceKey, out var key) ? key.Identifier : null;

            // Every case needs a key, also when the source names none: its value would otherwise look better than it is.
            var attributesJson = type == ContainerType.Case
                ? GameAttributeSerializer.Serialize(new CounterStrike2ContainerAttributes(odds!.StatTrakProbability, RequiresKey: true))
                : null;

            if (!existing.TryGetValue(itemIdentifier, out var container))
            {
                var created = new Container
                {
                    ItemIdentifier = itemIdentifier,
                    ContainerType = type,
                    KeyItemIdentifier = keyItemIdentifier,
                    AttributesJson = attributesJson,
                    CreatedAtUtc = context.NowUtc,
                };
                database.Set<Container>().Add(created);
                inserted.Add((created, source));
                existing[itemIdentifier] = created;
                added++;
                continue;
            }

            var isChanged = false;
            if (container.ContainerType != type)
            {
                container.ContainerType = type;
                isChanged = true;
            }

            if (container.KeyItemIdentifier != keyItemIdentifier)
            {
                container.KeyItemIdentifier = keyItemIdentifier;
                isChanged = true;
            }

            // MySQL stores JSON in its own layout, so the values are compared, not the texts.
            if (GameAttributeSerializer.Deserialize<CounterStrike2ContainerAttributes>(container.AttributesJson)
                != GameAttributeSerializer.Deserialize<CounterStrike2ContainerAttributes>(attributesJson))
            {
                container.AttributesJson = attributesJson;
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

        short? rareSpecialRarity = tierRarities.Where(entry => entry.Tier == RareSpecialTier).Select(entry => (short?)entry.RarityIdentifier).FirstOrDefault();
        var contentsAdded = await InsertMissingContentsAsync(planned, existing, items, gameIdentifier, rareSpecialRarity, settings.InsertBatchSize, cancellationToken);
        var (oddsAdded, oddsChanged) = odds is null
            ? (0, 0)
            : await UpsertOddsAsync(planned, existing, items, odds, tierRarities, gameIdentifier, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        database.ChangeTracker.Clear();

        foreach (var (container, source) in inserted)
        {
            importLog.Add(new CatalogueReleaseCandidate(
                GameUpdateEntityType.Container,
                source.SourceKey,
                source.Name,
                container.Identifier,
                ContentItemIdentifiers(source, items)));
        }

        LogCounts(logger, added, changed, unchanged, contentsAdded, oddsAdded, oddsChanged);
        return new CatalogueImportCounts(TableName, added, changed, unchanged);
    }

    private static List<int> ContentItemIdentifiers(CatalogueContainer source, Dictionary<string, CatalogueItemLookup.Entry> items) =>
        source.Contents
            .Where(content => items.ContainsKey(content.ItemSourceKey))
            .Select(content => items[content.ItemSourceKey].PricedIdentifier)
            .Distinct()
            .Order()
            .ToList();

    private async Task<int> InsertMissingContentsAsync(
        List<CatalogueContainer> planned,
        Dictionary<int, Container> containers,
        Dictionary<string, CatalogueItemLookup.Entry> items,
        short gameIdentifier,
        short? rareSpecialRarity,
        int batchSize,
        CancellationToken cancellationToken)
    {
        if (rareSpecialRarity is not null)
        {
            // The rare special items of cases imported before they had a rarity of their own.
            var caseIdentifiers = containers.Values
                .Where(container => container.ContainerType == ContainerType.Case)
                .Select(container => container.Identifier)
                .ToList();
            await database.Set<ContainerContent>()
                .Where(content => content.IsSpecialItem
                    && content.RarityIdentifier != rareSpecialRarity
                    && caseIdentifiers.Contains(content.ContainerIdentifier))
                .ExecuteUpdateAsync(setters => setters.SetProperty(content => content.RarityIdentifier, rareSpecialRarity), cancellationToken);
        }

        var replacedIdentifiers = CatalogueItemLookup.ReplacedIdentifiers(items);
        await database.Set<ContainerContent>()
            .Where(content => replacedIdentifiers.Contains(content.ItemIdentifier))
            .ExecuteDeleteAsync(cancellationToken);

        var stored = await database.Set<ContainerContent>()
            .AsNoTracking()
            .Where(content => content.Item!.GameIdentifier == gameIdentifier)
            .Select(content => new { content.ContainerIdentifier, content.ItemIdentifier })
            .ToListAsync(cancellationToken);
        var known = stored.Select(content => (content.ContainerIdentifier, content.ItemIdentifier)).ToHashSet();

        var pending = 0;
        var contentsAdded = 0;
        foreach (var source in planned)
        {
            var containerIdentifier = containers[items[source.SourceKey].Identifier].Identifier;
            foreach (var content in source.Contents)
            {
                if (!items.TryGetValue(content.ItemSourceKey, out var item) || !known.Add((containerIdentifier, item.PricedIdentifier)))
                {
                    continue;
                }

                database.Set<ContainerContent>().Add(new ContainerContent
                {
                    ContainerIdentifier = containerIdentifier,
                    ItemIdentifier = item.PricedIdentifier,
                    RarityIdentifier = content.IsSpecialItem && source.ContainerType == CatalogueContainerType.Case
                        ? rareSpecialRarity ?? item.RarityIdentifier
                        : item.RarityIdentifier,
                    IsSpecialItem = content.IsSpecialItem,
                });
                contentsAdded++;
                if (++pending >= batchSize)
                {
                    await database.SaveChangesAsync(cancellationToken);
                    pending = 0;
                }
            }
        }

        await database.SaveChangesAsync(cancellationToken);
        return contentsAdded;
    }

    private async Task<(int Added, int Changed)> UpsertOddsAsync(
        List<CatalogueContainer> planned,
        Dictionary<int, Container> containers,
        Dictionary<string, CatalogueItemLookup.Entry> items,
        ContainerRarityOddsFile odds,
        IReadOnlyList<(string Tier, short RarityIdentifier, decimal Probability)> tierRarities,
        short gameIdentifier,
        CancellationToken cancellationToken)
    {
        var existing = await database.Set<ContainerRarityOdds>()
            .Where(row => database.Set<Container>().Any(container => container.Identifier == row.ContainerIdentifier && container.Item!.GameIdentifier == gameIdentifier))
            .ToDictionaryAsync(row => (row.ContainerIdentifier, row.RarityIdentifier), cancellationToken);

        int added = 0, changed = 0;
        foreach (var source in planned.Where(container => container.ContainerType == CatalogueContainerType.Case))
        {
            var containerIdentifier = containers[items[source.SourceKey].Identifier].Identifier;
            foreach (var (_, rarityIdentifier, probability) in tierRarities)
            {
                if (!existing.TryGetValue((containerIdentifier, rarityIdentifier), out var row))
                {
                    database.Set<ContainerRarityOdds>().Add(new ContainerRarityOdds
                    {
                        ContainerIdentifier = containerIdentifier,
                        RarityIdentifier = rarityIdentifier,
                        Probability = probability,
                        SourceUrl = odds.SourceUrl,
                    });
                    added++;
                    continue;
                }

                var isChanged = false;
                if (row.Probability != probability)
                {
                    row.Probability = probability;
                    isChanged = true;
                }

                if (!string.Equals(row.SourceUrl, odds.SourceUrl, StringComparison.Ordinal))
                {
                    row.SourceUrl = odds.SourceUrl;
                    isChanged = true;
                }

                if (isChanged)
                {
                    changed++;
                }
            }
        }

        await database.SaveChangesAsync(cancellationToken);
        return (added, changed);
    }

    /// <summary>The source has no rarity for the rare special items (it calls them Covert), so the import adds one.</summary>
    private async Task EnsureRareSpecialRarityAsync(
        short gameIdentifier,
        CatalogueContainerImportOptions settings,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        if (!settings.OddsTierRarityKeys.TryGetValue(RareSpecialTier, out var rarityKey)
            || string.IsNullOrWhiteSpace(rarityKey)
            || await database.Set<Rarity>().AnyAsync(rarity => rarity.GameIdentifier == gameIdentifier && rarity.RarityKey == rarityKey, cancellationToken))
        {
            return;
        }

        database.Set<Rarity>().Add(new Rarity
        {
            GameIdentifier = gameIdentifier,
            RarityKey = rarityKey,
            Name = settings.RareSpecialName,
            ColourHex = settings.RareSpecialColourHex,
            SortOrder = (short)settings.RareSpecialSortOrder,
            CreatedAtUtc = nowUtc,
        });
        await database.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The stored rarity and probability of every tier of the file that has a configured, existing rarity.</summary>
    private async Task<List<(string Tier, short RarityIdentifier, decimal Probability)>> ReadTierRaritiesAsync(
        short gameIdentifier,
        ContainerRarityOddsFile odds,
        CatalogueContainerImportOptions settings,
        CancellationToken cancellationToken)
    {
        var rarities = await database.Set<Rarity>()
            .AsNoTracking()
            .Where(rarity => rarity.GameIdentifier == gameIdentifier)
            .ToDictionaryAsync(rarity => rarity.RarityKey, rarity => rarity.Identifier, StringComparer.Ordinal, cancellationToken);

        var result = new List<(string Tier, short RarityIdentifier, decimal Probability)>();
        foreach (var (tier, probability) in odds.Odds.OrderBy(entry => entry.Key, StringComparer.Ordinal))
        {
            if (!settings.OddsTierRarityKeys.TryGetValue(tier, out var rarityKey) || string.IsNullOrWhiteSpace(rarityKey))
            {
                continue;
            }

            if (!rarities.TryGetValue(rarityKey, out var rarityIdentifier))
            {
                LogUnknownTierRarity(logger, tier, rarityKey);
                continue;
            }

            if (result.Any(entry => entry.RarityIdentifier == rarityIdentifier))
            {
                throw new CatalogueImportException($"Two tiers of the container odds map to the rarity '{rarityKey}' (CatalogueImport:Containers:OddsTierRarityKeys).");
            }

            result.Add((tier, rarityIdentifier, probability));
        }

        return result;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "ContainerImportStep: {SkippedCount} containers of the snapshot have no items row and were skipped.")]
    private static partial void LogSkippedContainers(ILogger logger, int skippedCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "ContainerImportStep: the odds tier {Tier} maps to the rarity {RarityKey}, which has no rarities row; the tier is not stored.")]
    private static partial void LogUnknownTierRarity(ILogger logger, string tier, string rarityKey);

    [LoggerMessage(Level = LogLevel.Information, Message = "ContainerImportStep: containers {Added} added, {Changed} changed, {Unchanged} unchanged; container_contents {ContentsAdded} added; container_rarity_odds {OddsAdded} added, {OddsChanged} changed.")]
    private static partial void LogCounts(ILogger logger, int added, int changed, int unchanged, int contentsAdded, int oddsAdded, int oddsChanged);
}
