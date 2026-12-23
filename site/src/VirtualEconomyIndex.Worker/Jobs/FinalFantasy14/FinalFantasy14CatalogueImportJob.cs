using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.Universalis;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.FinalFantasy14;

/// <summary>
/// Creates and updates the catalogue of Final Fantasy XIV (EXP-031): every item that can be sold on the market board, in the
/// category it has there, with a variant for normal quality and, where it exists, one for high quality.
/// </summary>
public sealed class FinalFantasy14CatalogueImportJob(
    IUniversalisItemClient itemClient,
    ExchangeCatalogueWriter writer,
    IOptions<FinalFantasy14Options> options,
    TimeProvider timeProvider) : IBackgroundJob
{
    /// <summary>The state from which <see cref="ExchangeCatalogueWriter"/> starts at the first item.</summary>
    private const string FirstBatch = "0";

    public string Name => nameof(FinalFantasy14CatalogueImportJob);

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

        // The list takes a good part of a step to read, so the writing may start in the next one.
        var stopAtUtc = context.DeadlineUtc.AddSeconds(-settings.SecondsKeptForWriting);
        IReadOnlyList<UniversalisItem>? items = await itemClient.GetItemsAsync(stopAtUtc, cancellationToken);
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

        // The categories stand in the order of the market board: arms, armor, items, housing.
        target = target with
        {
            CategoryNames = [.. items.OrderBy(item => item.CategoryGroup).ThenBy(item => item.CategoryName, StringComparer.Ordinal).Select(item => item.CategoryName).Distinct(StringComparer.Ordinal)],
        };
        return await writer.WriteAsync(target, [.. items.Select(Describe)], context, cancellationToken);
    }

    private static ExchangeCatalogueItem Describe(UniversalisItem item)
    {
        List<ExchangeCatalogueVariant> variants = [new("Normal quality", new UniversalisItemKey(item.Identifier, false).ToString())];
        if (item.HasHighQuality)
        {
            variants.Add(new("High quality", new UniversalisItemKey(item.Identifier, true).ToString()));
        }

        return new ExchangeCatalogueItem(
            item.Identifier.ToString(CultureInfo.InvariantCulture),
            item.Name,
            item.CategoryName,
            GameAttributeSerializer.Serialize(new FinalFantasy14Item(item.Identifier, item.ItemLevel, item.HasHighQuality, item.ColourHex, item.IsMetallicColour)),
            variants)
        {
            Picture = item.Picture,
        };
    }
}
