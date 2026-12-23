using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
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
    VirtualEconomyIndexDbContext database,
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

        var target = new ExchangeCatalogueTarget(settings.GameSlug, settings.ItemClassKey, [settings.MarketplaceSlug], GuildWars2Categories.Names, settings.BatchSize, settings.PictureAddressPattern);
        await writer.EnsureReadyAsync(target, cancellationToken);

        // A paused source fails the step, so that the next call tries again; a finished run would wait a week.
        var sales = await client.GetSalesAsync(cancellationToken);
        var mostTraded = sales
            .Where(item => item.ValueLastSevenDays > 0m)
            .OrderByDescending(item => item.ValueLastSevenDays)
            .ThenBy(item => item.ItemIdentifier, StringComparer.Ordinal)
            .Take(settings.MaximumItems)
            .Select(item => item.ItemIdentifier)
            .ToList();
        // An item that fell out of the list still gets its new name or picture.
        var stored = await database.Set<Item>()
            .Where(item => database.Set<Game>().Any(game => game.Identifier == item.GameIdentifier && game.Slug == settings.GameSlug))
            .Select(item => item.SourceKey)
            .ToListAsync(cancellationToken);
        var facts = await client.GetItemsAsync([.. mostTraded.Union(stored, StringComparer.Ordinal)], cancellationToken);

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
            GameAttributeSerializer.Serialize(new GuildWars2Item(item.Identifier, item.Type))) { Picture = item.Picture });
        return await writer.WriteAsync(target, [.. items], context, cancellationToken);
    }
}
