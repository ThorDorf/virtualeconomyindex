using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.WarframeMarket;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.Warframe;

/// <summary>
/// Keeps the catalogue of Warframe (EXP-035): the items players spend the most platinum on. A mod or an arcane has two prices,
/// unranked and at its highest rank. An item that falls out of the list stays. While the connector is switched off it does nothing.
/// </summary>
public sealed class WarframeCatalogueImportJob(
    WarframeMarketClient client,
    ExchangeCatalogueWriter writer,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptions<WarframeJobsOptions> options,
    TimeProvider timeProvider) : IBackgroundJob
{
    /// <summary>The last days whose trades are looked for; the newest is published some hours after midnight.</summary>
    private const int DaysTried = 3;

    public string Name => nameof(WarframeCatalogueImportJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        if (!connectorOptions.Get(WarframeMarketConnector.StaticConnectorName).Enabled)
        {
            return JobStepResult.Completed(0, 0, "The connector is switched off.");
        }

        var target = new ExchangeCatalogueTarget(settings.GameSlug, settings.ItemClassKey, [settings.MarketplaceSlug], WarframeCategories.Names, settings.BatchSize);
        if (!await writer.IsReadyAsync(target, cancellationToken))
        {
            return JobStepResult.Completed(0, 0, "The game or its exchange does not exist yet.");
        }

        var tradedValues = await ReadTradedValuesAsync(cancellationToken);
        var items = (await client.GetItemsAsync(cancellationToken))
            .Where(item => tradedValues.ContainsKey(item.Name))
            .OrderByDescending(item => tradedValues[item.Name])
            .ThenBy(item => item.Slug, StringComparer.Ordinal)
            .Take(settings.MaximumItems)
            .ToList();
        if (items.Count < settings.MinimumItems)
        {
            throw new CatalogueImportException(string.Create(
                CultureInfo.InvariantCulture,
                $"The item list has {items.Count} traded items; at least {settings.MinimumItems} are required. Nothing was written."));
        }

        return await writer.WriteAsync(
            target,
            [.. items.OrderBy(item => item.Slug, StringComparer.Ordinal).Select(ToCatalogueItem)],
            context,
            cancellationToken);
    }

    private static ExchangeCatalogueItem ToCatalogueItem(WarframeMarketItem item) => new(
        item.Slug,
        item.Name,
        WarframeCategories.GetCategoryName(item.Tags),
        GameAttributeSerializer.Serialize(new WarframeItem(item.MaximumRank)),
        item.MaximumRank is { } maximumRank
            ? [ToVariant(item.Slug, 0), ToVariant(item.Slug, maximumRank)]
            : [new ExchangeCatalogueVariant("Standard", item.Slug)]);

    private static ExchangeCatalogueVariant ToVariant(string slug, int rank) => new(
        WarframeVariant.GetLabel(rank),
        WarframeMarketConnector.GetIdentifier(slug, rank),
        GameAttributeSerializer.Serialize(new WarframeVariant(rank)));

    /// <summary>The platinum spent on every item on the last published day, all ranks together, by name.</summary>
    private async Task<Dictionary<string, decimal>> ReadTradedValuesAsync(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        for (var daysAgo = 1; daysAgo <= DaysTried; daysAgo++)
        {
            if (await client.GetDailyTradesAsync(today.AddDays(-daysAgo), cancellationToken) is { } trades)
            {
                return trades
                    .GroupBy(trade => trade.Name, StringComparer.Ordinal)
                    .ToDictionary(item => item.Key, item => item.Sum(trade => trade.AveragePrice * trade.Volume), StringComparer.Ordinal);
            }
        }

        throw new CatalogueImportException("The trades of the last days are not published. Nothing was written.");
    }
}
