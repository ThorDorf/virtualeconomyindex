using VirtualEconomyIndex.Data.AccountServices.InventoryRequests;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Ingestion.SteamInventory;

namespace VirtualEconomyIndex.Web.Pages.Tools.InventoryValue;

/// <summary>
/// Reads a requested inventory from Steam while its visitor waits. One inventory at a time: whoever comes meanwhile stays
/// queued and asks again, so a rush of visitors never becomes a rush of requests.
/// </summary>
public sealed class InventoryReader(ISteamInventoryClient client) : IDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);

    public void Dispose() => gate.Dispose();

    /// <summary>Ends the queued read behind the token; does nothing while another one is running.</summary>
    /// <remarks>It takes no cancellation token: a read whose visitor left still answers the next one for the same profile.</remarks>
    public async Task ReadAsync(IInventoryFetchRequestService requests, string gameSlug, string resultToken)
    {
        ArgumentNullException.ThrowIfNull(requests);
        if (!await gate.WaitAsync(0))
        {
            return;
        }

        try
        {
            // Another view of the same address may have read it since.
            if (await requests.GetAsync(resultToken, CancellationToken.None) is not { State: InventoryImportStatus.Queued } request)
            {
                return;
            }

            var steamIdentifier = request.SteamIdentifier;
            if (steamIdentifier is null && request.ProfileName is { } profileName)
            {
                var profile = await client.ResolveProfileNameAsync(profileName, CancellationToken.None);
                if (profile.SteamIdentifier is null)
                {
                    await requests.CompleteAsync(resultToken, ToStatus(profile.Status), null, [], CancellationToken.None);
                    return;
                }

                steamIdentifier = profile.SteamIdentifier;
                if (await requests.FindRecentAsync(gameSlug, steamIdentifier, CancellationToken.None) is { } recent)
                {
                    await requests.CompleteAsync(resultToken, InventoryImportStatus.Done, steamIdentifier, recent, CancellationToken.None);
                    return;
                }
            }

            var inventory = steamIdentifier is null
                ? new SteamInventoryFetchResult(SteamInventoryStatus.NotFound, [])
                : await client.FetchAsync(steamIdentifier, gameSlug, CancellationToken.None);
            await requests.CompleteAsync(
                resultToken,
                ToStatus(inventory.Status),
                steamIdentifier,
                inventory.Lines.Select(line => new InventoryLine(line.MarketHashName, line.Quantity)).ToList(),
                CancellationToken.None);
        }
        finally
        {
            gate.Release();
        }
    }

    private static InventoryImportStatus ToStatus(SteamInventoryStatus status) => status switch
    {
        SteamInventoryStatus.Done => InventoryImportStatus.Done,
        SteamInventoryStatus.PrivateInventory => InventoryImportStatus.PrivateInventory,
        SteamInventoryStatus.NotFound => InventoryImportStatus.NotFound,
        _ => InventoryImportStatus.SourceUnavailable,
    };
}
