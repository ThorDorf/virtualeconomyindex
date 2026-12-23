using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;

/// <summary>
/// Keeps the <c>marketplaces</c> and <c>indexes</c> rows equal to configuration (architecture section 4.2), so a connector fragment
/// or an index definition is enough to create its row and a kill switch reaches the database without a deployment.
/// <list type="bullet">
/// <item>Marketplaces: upsert by <c>connector_name</c> from <c>Marketplaces:&lt;Name&gt;</c> and <c>Connectors:&lt;Name&gt;</c>. On insert only:
/// <c>allows_api_redistribution</c>, <c>permission_status</c> and <c>sort_order</c>. Rows without a section are left untouched.</item>
/// <item>Indexes: upsert by <c>configuration_key</c>. On insert only: <c>divisor</c> and <c>status</c>. Never overwritten:
/// <c>divisor</c>, <c>status</c>, <c>current_value</c>, <c>previous_close_value</c>.</item>
/// <item>A changed <c>is_displayed</c> writes the marketplace's cache tag with <c>purges_edge</c> true.</item>
/// <item>A source with <c>RequiresReferencePrice</c> that becomes displayed loses its stored listing summaries first: they were written
/// before the rule and were never compared with a reference price. The next full pass of the connector fills them again.</item>
/// <item>A configuration error is logged at <c>Critical</c>, stops the application and writes nothing.</item>
/// </list>
/// Every row is compared with configuration, so a repeated step leaves the same rows.
/// </summary>
public sealed partial class MarketplaceConfigurationSyncJob(
    VirtualEconomyIndexDbContext database,
    IConfiguration configuration,
    ICacheInvalidationEventWriter cacheInvalidationEventWriter,
    IHostApplicationLifetime applicationLifetime,
    TimeProvider timeProvider,
    ILogger<MarketplaceConfigurationSyncJob> logger) : IBackgroundJob
{
    public string Name => nameof(MarketplaceConfigurationSyncJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        try
        {
            return await SynchroniseAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (MarketplaceConfigurationException exception)
        {
            LogConfigurationError(logger, exception.ConfigurationKey, exception.Message);
            applicationLifetime.StopApplication();

            // Thrown as well, so that the runner records the step as Failed with the key in its error text.
            throw;
        }
    }

    private async Task<JobStepResult> SynchroniseAsync(CancellationToken cancellationToken)
    {
        var marketplaceDefinitions = MarketplaceConfigurationReader.ReadMarketplaces(configuration);
        var indexDefinitions = MarketplaceConfigurationReader.ReadIndexes(configuration);

        var currencyIdentifiers = await database.Set<Currency>().AsNoTracking()
            .ToDictionaryAsync(currency => currency.Code, currency => currency.Identifier, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);
        var gameIdentifiers = await database.Set<Game>().AsNoTracking()
            .ToDictionaryAsync(game => game.Slug, game => game.Identifier, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);
        var existingMarketplaces = await database.Set<Marketplace>()
            .ToDictionaryAsync(marketplace => marketplace.ConnectorName, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

        // The MySQL provider cannot read a DATE column into DateOnly, so the date is read as year, month and day.
        var indexRows = await database.Set<MarketIndex>().AsNoTracking()
            .Select(index => new
            {
                index.Identifier,
                index.Slug,
                index.ConfigurationKey,
                index.Name,
                index.GameIdentifier,
                index.BaseValue,
                index.BaseDate.Year,
                index.BaseDate.Month,
                index.BaseDate.Day,
                index.Status,
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var existingIndexes = indexRows.ToDictionary(
            row => row.ConfigurationKey,
            row => new ExistingIndex(row.Identifier, row.Slug, row.ConfigurationKey, row.Name, row.GameIdentifier, row.BaseValue, new DateOnly(row.Year, row.Month, row.Day), row.Status),
            StringComparer.OrdinalIgnoreCase);

        // Everything is checked before anything is written.
        ValidateMarketplaces(marketplaceDefinitions, currencyIdentifiers, existingMarketplaces);
        ValidateIndexes(indexDefinitions, gameIdentifiers, existingIndexes);

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var createdAtUtc = new DateTime(nowUtc.Ticks - (nowUtc.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);

        var marketplaceCounts = SynchroniseMarketplaces(marketplaceDefinitions, currencyIdentifiers, existingMarketplaces, createdAtUtc, out var purgeTags);
        var indexCounts = SynchroniseIndexes(indexDefinitions, gameIdentifiers, existingIndexes, createdAtUtc, DateOnly.FromDateTime(createdAtUtc));

        var newlyDisplayedIdentifiers = marketplaceDefinitions
            .Where(definition => definition is { IsDisplayed: true, RequiresReferencePrice: true })
            .Select(definition => existingMarketplaces.GetValueOrDefault(definition.ConnectorName))
            .Where(marketplace => marketplace is not null && !database.Entry(marketplace).Property(row => row.IsDisplayed).OriginalValue)
            .Select(marketplace => marketplace!.Identifier)
            .ToList();
        if (newlyDisplayedIdentifiers.Count > 0)
        {
            await database.Set<MarketplaceListingSummary>()
                .Where(summary => newlyDisplayedIdentifiers.Contains(summary.MarketplaceIdentifier))
                .ExecuteDeleteAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        // The events go first: a save that fails afterwards only repeats a harmless purge at the next step, whereas a lost
        // event would leave the cached pages showing a marketplace that is no longer displayed.
        await cacheInvalidationEventWriter.WriteAsync(purgeTags, purgesEdge: true, cancellationToken).ConfigureAwait(false);
        await database.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        database.ChangeTracker.Clear();

        LogSynchronised(
            logger,
            marketplaceCounts.Inserted,
            marketplaceCounts.Updated,
            marketplaceCounts.Unchanged,
            indexCounts.Inserted,
            indexCounts.Updated,
            indexCounts.Unchanged,
            indexCounts.Skipped,
            purgeTags.Count);

        return JobStepResult.Completed(
            marketplaceCounts.Inserted + marketplaceCounts.Updated + indexCounts.Inserted + indexCounts.Updated,
            0,
            string.Create(
                CultureInfo.InvariantCulture,
                $"Marketplaces: {marketplaceCounts.Inserted} inserted, {marketplaceCounts.Updated} updated, {marketplaceCounts.Unchanged} unchanged. Indexes: {indexCounts.Inserted} inserted, {indexCounts.Updated} updated, {indexCounts.Unchanged} unchanged, {indexCounts.Skipped} skipped. Purge events: {purgeTags.Count}."));
    }

    private static void ValidateMarketplaces(
        IReadOnlyList<MarketplaceDefinition> definitions,
        Dictionary<string, short> currencyIdentifiers,
        Dictionary<string, Marketplace> existingMarketplaces)
    {
        var rowsBySlug = existingMarketplaces.Values.ToDictionary(marketplace => marketplace.Slug, StringComparer.Ordinal);
        foreach (var definition in definitions)
        {
            var key = $"{MarketplaceConfigurationReader.MarketplacesSectionName}:{definition.ConnectorName}";
            if (!currencyIdentifiers.ContainsKey(definition.QuoteCurrencyCode))
            {
                throw new MarketplaceConfigurationException($"{key}:QuoteCurrencyCode", $"the currency '{definition.QuoteCurrencyCode}' is not in the currencies table.");
            }

            if (rowsBySlug.TryGetValue(definition.Slug, out var owner)
                && !string.Equals(owner.ConnectorName, definition.ConnectorName, StringComparison.OrdinalIgnoreCase))
            {
                throw new MarketplaceConfigurationException($"{key}:Slug", $"the slug '{definition.Slug}' already belongs to the marketplace row of '{owner.ConnectorName}'.");
            }
        }
    }

    private static void ValidateIndexes(
        IReadOnlyList<IndexDefinition> definitions,
        Dictionary<string, short> gameIdentifiers,
        Dictionary<string, ExistingIndex> existingIndexes)
    {
        var rowsBySlug = existingIndexes.Values.ToDictionary(index => index.Slug, StringComparer.Ordinal);
        foreach (var definition in definitions)
        {
            var key = $"{MarketplaceConfigurationReader.IndexDefinitionsSectionName}:{definition.ConfigurationKey}";
            if (definition.GameSlug is not null && !gameIdentifiers.ContainsKey(definition.GameSlug))
            {
                throw new MarketplaceConfigurationException($"{key}:GameSlug", $"the game '{definition.GameSlug}' is not in the games table.");
            }

            if (rowsBySlug.TryGetValue(definition.ConfigurationKey, out var owner)
                && !string.Equals(owner.ConfigurationKey, definition.ConfigurationKey, StringComparison.OrdinalIgnoreCase))
            {
                throw new MarketplaceConfigurationException(key, $"the slug '{definition.ConfigurationKey}' already belongs to the index row of '{owner.ConfigurationKey}'.");
            }
        }
    }

    private RowCounts SynchroniseMarketplaces(
        IReadOnlyList<MarketplaceDefinition> definitions,
        Dictionary<string, short> currencyIdentifiers,
        Dictionary<string, Marketplace> existingMarketplaces,
        DateTime createdAtUtc,
        out List<string> purgeTags)
    {
        purgeTags = [];
        var counts = new RowCounts();
        short highestSortOrder = existingMarketplaces.Count == 0 ? (short)0 : existingMarketplaces.Values.Max(marketplace => marketplace.SortOrder);

        foreach (var definition in definitions)
        {
            var currencyIdentifier = currencyIdentifiers[definition.QuoteCurrencyCode];
            if (!existingMarketplaces.TryGetValue(definition.ConnectorName, out var row))
            {
                highestSortOrder++;
                database.Set<Marketplace>().Add(new Marketplace
                {
                    CreatedAtUtc = createdAtUtc,
                    ConnectorName = definition.ConnectorName,
                    Slug = definition.Slug,
                    Name = definition.Name,
                    WebsiteUrl = definition.WebsiteUrl,
                    MarketplaceType = definition.MarketplaceType,
                    QuoteCurrencyIdentifier = currencyIdentifier,
                    IsEnabled = definition.IsEnabled,
                    IsDisplayed = definition.IsDisplayed,
                    IncludesInReferencePrice = definition.IncludesInReferencePrice,
                    AllowsApiRedistribution = false,
                    PermissionStatus = PermissionStatus.NotAsked,
                    SortOrder = highestSortOrder,
                });
                counts.Inserted++;
                continue;
            }

            var changed = false;
            changed |= Assign(row.Slug, definition.Slug, value => row.Slug = value);
            changed |= Assign(row.Name, definition.Name, value => row.Name = value);
            changed |= Assign(row.WebsiteUrl, definition.WebsiteUrl, value => row.WebsiteUrl = value);
            changed |= Assign(row.MarketplaceType, definition.MarketplaceType, value => row.MarketplaceType = value);
            changed |= Assign(row.QuoteCurrencyIdentifier, currencyIdentifier, value => row.QuoteCurrencyIdentifier = value);
            changed |= Assign(row.IsEnabled, definition.IsEnabled, value => row.IsEnabled = value);
            changed |= Assign(row.IncludesInReferencePrice, definition.IncludesInReferencePrice, value => row.IncludesInReferencePrice = value);
            if (Assign(row.IsDisplayed, definition.IsDisplayed, value => row.IsDisplayed = value))
            {
                changed = true;
                purgeTags.Add(CacheTags.Marketplace(row.Identifier));
            }

            if (changed)
            {
                counts.Updated++;
            }
            else
            {
                counts.Unchanged++;
            }
        }

        return counts;
    }

    private IndexCounts SynchroniseIndexes(
        IReadOnlyList<IndexDefinition> definitions,
        Dictionary<string, short> gameIdentifiers,
        Dictionary<string, ExistingIndex> existingIndexes,
        DateTime createdAtUtc,
        DateOnly today)
    {
        var counts = new IndexCounts();
        foreach (var definition in definitions)
        {
            short? gameIdentifier = definition.GameSlug is null ? null : gameIdentifiers[definition.GameSlug];
            var baseValue = decimal.Round(definition.BaseValue, 4, MidpointRounding.AwayFromZero);

            if (!existingIndexes.TryGetValue(definition.ConfigurationKey, out var row))
            {
                if (!definition.IsDirectValue && definition.BaseDate is null)
                {
                    LogDefinitionSkipped(logger, definition.ConfigurationKey);
                    counts.Skipped++;
                    continue;
                }

                // A DirectValue index takes its value from a provider, so it has no base date or base value of its own.
                database.Set<MarketIndex>().Add(new MarketIndex
                {
                    CreatedAtUtc = createdAtUtc,
                    Slug = definition.ConfigurationKey,
                    ConfigurationKey = definition.ConfigurationKey,
                    Name = definition.Name,
                    GameIdentifier = gameIdentifier,
                    BaseValue = definition.IsDirectValue ? 0m : baseValue,
                    BaseDate = definition.IsDirectValue ? today : definition.BaseDate!.Value,
                    Divisor = 1m,
                    Status = definition.IsDirectValue ? IndexStatus.Live : IndexStatus.Draft,
                });
                counts.Inserted++;
                continue;
            }

            // A stub is attached so that only the columns that changed are written; the owner columns are never touched.
            var stub = new MarketIndex { Identifier = row.Identifier };
            database.Set<MarketIndex>().Attach(stub);
            var entry = database.Entry(stub);
            var changed = false;
            if (row.Name != definition.Name)
            {
                entry.Property(index => index.Name).CurrentValue = definition.Name;
                entry.Property(index => index.Name).IsModified = true;
                changed = true;
            }

            if (row.GameIdentifier != gameIdentifier)
            {
                entry.Property(index => index.GameIdentifier).CurrentValue = gameIdentifier;
                entry.Property(index => index.GameIdentifier).IsModified = true;
                changed = true;
            }

            if (!definition.IsDirectValue)
            {
                if (definition.BaseDate is null)
                {
                    LogDefinitionSkipped(logger, definition.ConfigurationKey);
                }
                else
                {
                    if (row.BaseValue != baseValue)
                    {
                        entry.Property(index => index.BaseValue).CurrentValue = baseValue;
                        entry.Property(index => index.BaseValue).IsModified = true;
                        changed = true;
                    }

                    // The first constitution stores the day it happened, which may be later than the configured earliest date.
                    if (row.Status == IndexStatus.Draft && row.BaseDate != definition.BaseDate.Value)
                    {
                        entry.Property(index => index.BaseDate).CurrentValue = definition.BaseDate.Value;
                        entry.Property(index => index.BaseDate).IsModified = true;
                        changed = true;
                    }
                }
            }

            if (!changed)
            {
                entry.State = EntityState.Detached;
            }

            if (changed)
            {
                counts.Updated++;
            }
            else
            {
                counts.Unchanged++;
            }
        }

        return counts;
    }

    private static bool Assign<TValue>(TValue current, TValue wanted, Action<TValue> assign)
    {
        if (EqualityComparer<TValue>.Default.Equals(current, wanted))
        {
            return false;
        }

        assign(wanted);
        return true;
    }

    [LoggerMessage(Level = LogLevel.Critical, Message = "MarketplaceConfigurationSyncJob: configuration error at {ConfigurationKey}; nothing was written and the application stops. {Reason}")]
    private static partial void LogConfigurationError(ILogger logger, string configurationKey, string reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "MarketplaceConfigurationSyncJob: the index definition {ConfigurationKey} is skipped because its BaseDateUtc is empty.")]
    private static partial void LogDefinitionSkipped(ILogger logger, string configurationKey);

    [LoggerMessage(Level = LogLevel.Information, Message = "MarketplaceConfigurationSyncJob: marketplaces inserted {MarketplacesInserted}, updated {MarketplacesUpdated}, unchanged {MarketplacesUnchanged}; indexes inserted {IndexesInserted}, updated {IndexesUpdated}, unchanged {IndexesUnchanged}, skipped {IndexesSkipped}; purge events {PurgeEvents}.")]
    private static partial void LogSynchronised(
        ILogger logger,
        int marketplacesInserted,
        int marketplacesUpdated,
        int marketplacesUnchanged,
        int indexesInserted,
        int indexesUpdated,
        int indexesUnchanged,
        int indexesSkipped,
        int purgeEvents);

    private sealed record ExistingIndex(short Identifier, string Slug, string ConfigurationKey, string Name, short? GameIdentifier, decimal BaseValue, DateOnly BaseDate, IndexStatus Status);

    private sealed class RowCounts
    {
        public int Inserted { get; set; }

        public int Updated { get; set; }

        public int Unchanged { get; set; }
    }

    private sealed class IndexCounts
    {
        public int Inserted { get; set; }

        public int Updated { get; set; }

        public int Unchanged { get; set; }

        public int Skipped { get; set; }
    }
}
