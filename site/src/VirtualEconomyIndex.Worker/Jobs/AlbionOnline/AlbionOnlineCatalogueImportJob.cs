using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.AlbionOnline;

/// <summary>
/// Creates and updates the catalogue of Albion Online (EXP-053) from the item list that comes with the site, with a variant for each
/// enchantment level that is traded.
/// </summary>
public sealed class AlbionOnlineCatalogueImportJob(
    AlbionOnlineItemList itemList,
    ExchangeCatalogueWriter writer,
    IOptions<AlbionOnlineOptions> options) : IBackgroundJob
{
    public string Name => nameof(AlbionOnlineCatalogueImportJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        var items = itemList.Items;
        var target = new ExchangeCatalogueTarget(
            settings.GameSlug,
            settings.ItemClassKey,
            settings.MarketplaceSlugs,
            [.. items.Select(item => item.Category).Distinct(StringComparer.Ordinal)],
            settings.BatchSize);
        return await writer.IsReadyAsync(target, cancellationToken)
            ? await writer.WriteAsync(target, [.. items.Select(Describe)], context, cancellationToken)
            : JobStepResult.Completed(0, 0, "The game or one of its cities does not exist yet.");
    }

    private static ExchangeCatalogueItem Describe(AlbionOnlineItem item) => new(
        item.Identifier,
        item.Name,
        item.Category,
        GameAttributeSerializer.Serialize(new AlbionOnlineItemAttributes(item.Identifier, item.Tier)),
        [.. item.Enchantments.Select(enchantment => new ExchangeCatalogueVariant(GetLabel(item, enchantment), item.GetExternalIdentifier(enchantment)))]);

    /// <summary>
    /// Players write tier and enchantment as one number, "4.2". An item that is only traded without enchantment needs no such name, and an
    /// enchanted material has a name of its own.
    /// </summary>
    private static string GetLabel(AlbionOnlineItem item, int enchantment) => (item.Tier, item.Enchantments is not [0] && !item.Identifier.Contains("_LEVEL", StringComparison.Ordinal)) switch
    {
        ({ } tier, true) => string.Create(CultureInfo.InvariantCulture, $"Tier {tier}.{enchantment}"),
        (null, true) => string.Create(CultureInfo.InvariantCulture, $"Enchantment {enchantment}"),
        _ => "Standard",
    };
}
