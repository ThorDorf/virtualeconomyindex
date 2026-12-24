using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;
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
    IOptions<EveOnlineOptions> options,
    TimeProvider timeProvider) : IBackgroundJob
{
    /// <summary>The state from which <see cref="ExchangeCatalogueWriter"/> starts at the first item.</summary>
    private const string FirstBatch = "0";

    private const string ShipCategory = "Ships";

    private const string BlueprintEnding = " Blueprint";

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
            settings.BatchSize,
            settings.PictureAddressPattern);
        await writer.EnsureReadyAsync(target, cancellationToken);

        // The list takes most of a step to read, so the writing usually starts in the next one.
        var stopAtUtc = context.DeadlineUtc.AddSeconds(-settings.SecondsKeptForWriting);
        IReadOnlyList<EveItem>? items = await itemClient.GetItemsAsync(stopAtUtc, cancellationToken);
        if (items is null || timeProvider.GetUtcNow().UtcDateTime >= stopAtUtc)
        {
            return JobStepResult.Continue(context.SavedState ?? FirstBatch, 0, 0, null, "Reading the item list.");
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
        return await writer.WriteAsync(target, [.. items.Select(item => Describe(item, settings))], context, cancellationToken);
    }

    private static ExchangeCatalogueItem Describe(EveItem item, EveOnlineOptions settings) => new(
        item.Identifier.ToString(CultureInfo.InvariantCulture),
        item.Name,
        item.CategoryName,
        GameAttributeSerializer.Serialize(new EveOnlineItem(item.Identifier, item.GroupName)))
    {
        // The picture service keeps a blueprint under another kind than the thing it makes, and only a ship in a large size.
        Picture = settings.CategoriesWithoutPictures.Contains(item.CategoryName, StringComparer.Ordinal)
            ? null
            : item.Identifier.ToString(CultureInfo.InvariantCulture)
            + (item.Name.EndsWith(BlueprintEnding, StringComparison.Ordinal) ? "/bp" : item.CategoryName == ShipCategory ? "/render" : "/icon"),
    };
}
