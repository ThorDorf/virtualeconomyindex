using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Connectors.Skinport;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.SteamInventory;
using VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

namespace VirtualEconomyIndex.Web.Pages.FamousInventories;

/// <summary>
/// Reads the inventory that was read longest ago, one at a time with a long pause between two. Visitors who wait for their own items go
/// first: Steam's limit counts for both.
/// </summary>
public sealed partial class FamousInventoryRefresher(
    ISteamInventoryClient client,
    ConnectorPauseRegistry pauses,
    MySteamItemsStore visitors,
    SkinportVersionPrices skinport,
    FamousInventoryStore store,
    IOptions<FamousInventoriesOptions> options,
    TimeProvider timeProvider,
    ILogger<FamousInventoryRefresher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.RefreshEnabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(options.Value.MinutesBetweenReads), timeProvider);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                KeepVersionPrices();
                await ReadOldestAsync(stoppingToken);
            }
#pragma warning disable CA1031 // One inventory that cannot be read must not stop the others.
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogReadFailed(exception);
            }
        }
    }

    private async Task ReadOldestAsync(CancellationToken cancellationToken)
    {
        if (visitors.GetLine().Count > 0 || pauses.IsPaused(SteamInventoryClient.ConnectorName, out _))
        {
            return;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var (person, last) = options.Value.People
            .Select(person => (Person: person, Last: store.Find(person.Slug)))
            .OrderBy(entry => entry.Last?.ReadAtUtc ?? DateTime.MinValue)
            .FirstOrDefault();
        if (person is null || last?.ReadAtUtc > now.AddHours(-options.Value.RefreshHours))
        {
            return;
        }

        var result = await client.FetchAsync(person.SteamIdentifier, options.Value.GameSlug, cancellationToken);
        if (result.Status == SteamInventoryStatus.Done)
        {
            store.Save(person.Slug, new StoredInventory(
                now,
                IsHidden: false,
                result.Lines.ToDictionary(line => line.MarketHashName, line => line.Quantity, StringComparer.Ordinal),
                [.. result.Versions.Select(line => new StoredVersion(line.MarketHashName, line.Version, line.Icon, line.Quantity))]));
        }
        else if (result.Status is SteamInventoryStatus.PrivateInventory or SteamInventoryStatus.NotFound)
        {
            // Who closes the inventory does not want it seen. It is asked again the next day.
            store.Save(person.Slug, new StoredInventory(now, IsHidden: true, new Dictionary<string, int>(), []));
        }
    }

    private void KeepVersionPrices()
    {
        if (skinport.CounterStrike is not { } prices)
        {
            return;
        }

        store.SaveVersionPrices(options.Value.People
            .SelectMany(person => store.Find(person.Slug)?.Versions ?? [])
            .DistinctBy(version => version.PriceKey)
            .Where(version => prices.ContainsKey((version.Name, version.Version)))
            .ToDictionary(version => version.PriceKey, version => prices[(version.Name, version.Version)], StringComparer.Ordinal));
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "An inventory could not be read again.")]
    private partial void LogReadFailed(Exception exception);
}
