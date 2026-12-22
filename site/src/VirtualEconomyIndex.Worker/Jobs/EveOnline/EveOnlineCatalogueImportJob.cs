using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.EveOnline;

/// <summary>
/// Creates and updates the catalogue of EVE Online (EXP-026): every item in a group of the regional market, in
/// the category of the top group there.
/// </summary>
public sealed class EveOnlineCatalogueImportJob(
    IEveItemClient itemClient,
    ExchangeCatalogueWriter writer,
    IOptions<EveOnlineOptions> options) : IBackgroundJob
{
    public string Name => nameof(EveOnlineCatalogueImportJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        var target = new ExchangeCatalogueTarget(
            settings.GameSlug,
            settings.ItemClassKey,
            settings.MarketplaceSlugs,
            [],
            settings.BatchSize);
        if (!await writer.IsReadyAsync(target, cancellationToken))
        {
            return JobStepResult.Completed(0, 0, "The game or one of its trade hubs does not exist yet.");
        }

        IReadOnlyList<EveItem> items;
        try
        {
            items = await itemClient.GetItemsAsync(cancellationToken);
        }
        catch (ConnectorPausedException paused)
        {
            return JobStepResult.Completed(0, 1, string.Create(CultureInfo.InvariantCulture, $"The source is paused until {paused.ResumeAtUtc:O}."));
        }

        if (items.Count < settings.MinimumItems)
        {
            throw new CatalogueImportException(string.Create(
                CultureInfo.InvariantCulture,
                $"The item list has {items.Count} items; at least {settings.MinimumItems} are required. Nothing was written."));
        }

        target = target with
        {
            CategoryNames = [.. items.Select(item => item.CategoryName).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)],
        };
        return await writer.WriteAsync(target, [.. items.Select(Describe)], context, cancellationToken);
    }

    private static ExchangeCatalogueItem Describe(EveItem item) => new(
        item.Identifier.ToString(CultureInfo.InvariantCulture),
        item.Name,
        item.CategoryName,
        GameAttributeSerializer.Serialize(new EveOnlineItem(item.Identifier, item.GroupName)));
}
