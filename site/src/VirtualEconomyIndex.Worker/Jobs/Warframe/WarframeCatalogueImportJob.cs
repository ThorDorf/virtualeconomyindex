using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.WarframeMarket;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.Warframe;

/// <summary>
/// Keeps the catalogue of Warframe (EXP-035): every arcane, and the other items players spend the most platinum on. A mod or an
/// arcane has two prices, unranked and at its highest rank. A set comes with its parts, so that the two can be compared. An item stays
/// once it is in, and new ones join only while there is room. While the connector is switched off it does nothing.
/// </summary>
public sealed class WarframeCatalogueImportJob(
    WarframeMarketClient client,
    ExchangeCatalogueWriter writer,
    VirtualEconomyIndexDbContext database,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptions<WarframeJobsOptions> options,
    TimeProvider timeProvider) : IBackgroundJob
{
    /// <summary>The last days whose trades are looked for; the newest is published some hours after midnight.</summary>
    private const int DaysTried = 3;

    private const string SetSuffix = "_set";

    public string Name => nameof(WarframeCatalogueImportJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        if (!connectorOptions.Get(WarframeMarketConnector.StaticConnectorName).Enabled)
        {
            return JobStepResult.Completed(0, 0, "The connector is switched off.");
        }

        var target = new ExchangeCatalogueTarget(settings.GameSlug, settings.ItemClassKey, [settings.MarketplaceSlug], WarframeCategories.Names, settings.BatchSize, settings.PictureAddressPattern);
        await writer.EnsureReadyAsync(target, cancellationToken);
        var tradedValues = await ReadTradedValuesAsync(cancellationToken);
        var listed = await client.GetItemsAsync(cancellationToken);
        var tradedCount = listed.Count(item => tradedValues.ContainsKey(item.Name));
        if (tradedCount < settings.MinimumItems)
        {
            throw new CatalogueImportException(string.Create(
                CultureInfo.InvariantCulture,
                $"The item list has {tradedCount} traded items; at least {settings.MinimumItems} are required. Nothing was written."));
        }

        var stored = await database.Set<Item>()
            .Where(item => database.Set<Game>().Any(game => game.Identifier == item.GameIdentifier && game.Slug == settings.GameSlug))
            .Select(item => item.SourceKey)
            .ToHashSetAsync(StringComparer.Ordinal, cancellationToken);
        var items = Select(listed, tradedValues, stored, settings.MaximumItems);
        return await writer.WriteAsync(
            target,
            [.. items.OrderBy(item => item.Slug, StringComparer.Ordinal).Select(ToCatalogueItem)],
            context,
            cancellationToken);
    }

    /// <summary>The stored items, then the arcanes, so that their list is whole, then the most traded others with their parts until the catalogue is full. A second step of one run selects the same.</summary>
    private static List<WarframeMarketItem> Select(
        IReadOnlyList<WarframeMarketItem> listed,
        Dictionary<string, decimal> tradedValues,
        HashSet<string> stored,
        int maximumItems)
    {
        var selected = new HashSet<string>(stored, StringComparer.Ordinal);
        foreach (var item in listed
            .Where(item => tradedValues.ContainsKey(item.Name))
            .OrderByDescending(IsArcane)
            .ThenByDescending(item => tradedValues[item.Name])
            .ThenBy(item => item.Slug, StringComparer.Ordinal))
        {
            // The parts of "akjagara_prime_set" are called "akjagara_prime_barrel" and so on.
            var partPrefix = item.Slug.EndsWith(SetSuffix, StringComparison.Ordinal) ? item.Slug[..^(SetSuffix.Length - 1)] : null;
            var joining = listed
                .Where(other => other == item || (partPrefix is not null && other.Slug.StartsWith(partPrefix, StringComparison.Ordinal)))
                .Select(other => other.Slug)
                .Where(slug => !selected.Contains(slug))
                .ToList();
            if (selected.Count + joining.Count <= maximumItems)
            {
                selected.UnionWith(joining);
            }
        }

        return [.. listed.Where(item => selected.Contains(item.Slug))];
    }

    private static bool IsArcane(WarframeMarketItem item) => WarframeCategories.GetCategoryName(item.Tags) == WarframeCategories.Arcanes;

    /// <summary>The first variant is the one its page opens with: players spend most on arcanes at their highest rank, and on mods unranked.</summary>
    private static ExchangeCatalogueItem ToCatalogueItem(WarframeMarketItem item) => new(
        item.Slug,
        item.Name,
        WarframeCategories.GetCategoryName(item.Tags),
        AttributesJson: null,
        item.MaximumRank is { } maximumRank
            ? IsArcane(item)
                ? [ToVariant(item.Slug, maximumRank), ToVariant(item.Slug, 0)]
                : [ToVariant(item.Slug, 0), ToVariant(item.Slug, maximumRank)]
            : [new ExchangeCatalogueVariant("Standard", item.Slug)])
    {
        Picture = item.Picture,
    };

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
