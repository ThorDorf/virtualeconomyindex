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
        await writer.EnsureReadyAsync(target, cancellationToken);

        IReadOnlyList<EveItem> items;
        var timeLeft = context.DeadlineUtc - timeProvider.GetUtcNow().UtcDateTime;
        using var deadline = new CancellationTokenSource(timeLeft > TimeSpan.Zero ? timeLeft : TimeSpan.Zero, timeProvider);
        using var reading = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
        try
        {
            items = await itemClient.GetItemsAsync(reading.Token);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            // The source has about two thousand groups and allows 20 requests a second; the client keeps the groups it has read.
            return JobStepResult.Continue("0", 0, 0, null, "The item list is not read to its end yet; the next step continues.");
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
