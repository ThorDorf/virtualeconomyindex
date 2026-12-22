using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.GuildWars2;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.GuildWars2;

/// <summary>
/// Keeps the catalogue of Guild Wars 2 (EXP-029): the items players spend the most gold on, not all 28,000 that can be traded.
/// An item that falls out of that list stays. While the connector is switched off it does nothing.
/// </summary>
public sealed class GuildWars2CatalogueImportJob(
    GuildWars2Client client,
    ExchangeCatalogueWriter writer,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptions<GuildWars2CatalogueImportJobOptions> options) : IBackgroundJob
{
    public string Name => nameof(GuildWars2CatalogueImportJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        if (!connectorOptions.Get(GuildWars2Connector.StaticConnectorName).Enabled)
        {
            return JobStepResult.Completed(0, 0, "The connector is switched off.");
        }

        var target = new ExchangeCatalogueTarget(settings.GameSlug, settings.ItemClassKey, [settings.MarketplaceSlug], GuildWars2Categories.Names, settings.BatchSize);
        if (!await writer.IsReadyAsync(target, cancellationToken))
        {
            return JobStepResult.Completed(0, 0, "The game or its exchange does not exist yet.");
        }

        IReadOnlyList<GuildWars2ItemFacts> facts;
        try
        {
            var sales = await client.GetSalesAsync(cancellationToken);
            var mostTraded = sales
                .Where(item => item.ValueLastSevenDays > 0m)
                .OrderByDescending(item => item.ValueLastSevenDays)
                .ThenBy(item => item.ItemIdentifier, StringComparer.Ordinal)
                .Take(settings.MaximumItems)
                .Select(item => item.ItemIdentifier)
                .ToList();
            facts = await client.GetItemsAsync(mostTraded, cancellationToken);
        }
        catch (ConnectorPausedException paused)
        {
            return JobStepResult.Completed(0, 1, string.Create(CultureInfo.InvariantCulture, $"The source is paused until {paused.ResumeAtUtc:O}."));
        }

        if (facts.Count < settings.MinimumItems)
        {
            throw new CatalogueImportException(string.Create(
                CultureInfo.InvariantCulture,
                $"The item list has {facts.Count} items; at least {settings.MinimumItems} are required. Nothing was written."));
        }

        // By identifier, so that a run in several steps meets the same batches although the sales have moved on.
        var items = facts.OrderBy(item => item.Identifier).Select(item => new ExchangeCatalogueItem(
            item.Identifier.ToString(CultureInfo.InvariantCulture),
            item.Name,
            GuildWars2Categories.GetCategoryName(item.Type),
            GameAttributeSerializer.Serialize(new GuildWars2Item(item.Identifier, item.Type, item.Rarity, item.Level, item.VendorValue))));
        return await writer.WriteAsync(target, [.. items], context, cancellationToken);
    }
}
