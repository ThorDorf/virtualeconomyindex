using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.SteamInventory;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>
/// Reads an inventory from Steam while its visitor waits, one game per call, and stops at the first game with a price unless the visitor wants them all. One visitor at a time: the others ask again, so a rush
/// of visitors never becomes a rush of requests. The pause between two requests is <c>Connectors:SteamInventory:RateLimit</c>.
/// </summary>
public sealed class MySteamItemsReader(ISteamInventoryClient client, IOptions<MySteamItemsOptions> options) : IDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);

    public void Dispose() => gate.Dispose();

    /// <summary>Takes the next step of <paramref name="read"/>; does nothing while another one is read.</summary>
    /// <remarks>It takes no cancellation token: a step whose visitor left is still worth keeping when the page is opened again.</remarks>
    public async Task StepAsync(MySteamItemsRead read, MySteamItemsPrices prices)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(prices);
        if (!await gate.WaitAsync(0))
        {
            return;
        }

        try
        {
            // Another view of the same address may have finished it since.
            if (read.State != MySteamItemsState.Reading)
            {
                return;
            }

            if (read.SteamIdentifier is null)
            {
                var profile = await client.ResolveProfileNameAsync(read.Profile.ProfileName!, CancellationToken.None);
                if (profile.SteamIdentifier is null)
                {
                    read.State = ToState(profile.Status);
                    return;
                }

                read.SteamIdentifier = profile.SteamIdentifier;
            }

            await ReadNextGameAsync(read, read.SteamIdentifier, prices);
            var isEnough = read.IsIncomplete
                || read.Games.Count == options.Value.GameSlugs.Count
                || (!read.IsEveryGameWanted && read.Games.Any(game => game.Items.Count > 0));
            if (read.State == MySteamItemsState.Reading && isEnough)
            {
                read.Summary = MySteamItemsSummary.Create(prices.Year, read.Games.SelectMany(game => game.Items), options.Value);
                read.State = MySteamItemsState.Done;
            }
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task ReadNextGameAsync(MySteamItemsRead read, string steamIdentifier, MySteamItemsPrices prices)
    {
        var gameSlug = options.Value.GameSlugs[read.Games.Count];
        var inventory = await client.FetchAsync(steamIdentifier, gameSlug, CancellationToken.None);
        if (inventory.Status != SteamInventoryStatus.Done && read.Games.Count == 0)
        {
            read.State = ToState(inventory.Status);
            return;
        }

        if (inventory.Status == SteamInventoryStatus.SourceUnavailable)
        {
            // What is there already is worth showing; the page says that the rest is missing.
            read.IsIncomplete = true;
            return;
        }

        // The first game proved that the inventory is public. A refusal after that means that the player has nothing in this game.
        var items = inventory.Lines.Count == 0
            ? []
            : await prices.GetAsync(gameSlug, [.. inventory.Lines.Select(line => (line.MarketHashName, line.Quantity))], CancellationToken.None);
        read.Games = [.. read.Games, new MySteamItemsGameRead(gameSlug, inventory.Lines.Sum(line => line.Quantity), items)];
    }

    private static MySteamItemsState ToState(SteamInventoryStatus status) => status switch
    {
        SteamInventoryStatus.PrivateInventory => MySteamItemsState.PrivateInventory,
        SteamInventoryStatus.NotFound => MySteamItemsState.NotFound,
        _ => MySteamItemsState.SteamUnavailable,
    };
}
