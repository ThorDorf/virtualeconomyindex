using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.SteamInventory;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>Reads one inventory from Steam, one game per call, and stops at the first game with a price unless the visitor wants them all.</summary>
/// <remarks>Only <see cref="MySteamItemsLine"/> calls it, for one visitor at a time.</remarks>
public sealed class MySteamItemsReader(
    ISteamInventoryClient client,
    ConnectorPauseRegistry pauses,
    IOptions<MySteamItemsOptions> options,
    TimeProvider timeProvider)
{
    /// <summary>Takes the next step of <paramref name="read"/>.</summary>
    public async Task StepAsync(MySteamItemsRead read, MySteamItemsPrices prices, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(prices);

        if (read.SteamIdentifier is null)
        {
            var profile = await client.ResolveProfileNameAsync(read.Profile.ProfileName!, cancellationToken);
            if (MayBeAskedAgain(read, profile.Status))
            {
                return;
            }

            if (profile.SteamIdentifier is null)
            {
                read.State = ToState(profile.Status);
                return;
            }

            read.SteamIdentifier = profile.SteamIdentifier;
        }

        await ReadNextGameAsync(read, read.SteamIdentifier, prices, cancellationToken);
        var isEnough = read.IsIncomplete
            || read.Games.Count == options.Value.GameSlugs.Count
            || (!read.IsEveryGameWanted && read.Games.Any(game => game.Items.Count > 0));
        if (read.State == MySteamItemsState.Reading && isEnough)
        {
            read.Summary = MySteamItemsSummary.Create(prices.Year, read.Games.SelectMany(game => game.Items), options.Value);
            read.ExpiresAt = timeProvider.GetUtcNow().AddMinutes(options.Value.KeepMinutes);
            read.State = MySteamItemsState.Done;
        }
    }

    private async Task ReadNextGameAsync(MySteamItemsRead read, string steamIdentifier, MySteamItemsPrices prices, CancellationToken cancellationToken)
    {
        var gameSlug = options.Value.GameSlugs[read.Games.Count];
        var inventory = await client.FetchAsync(steamIdentifier, gameSlug, cancellationToken);
        if (MayBeAskedAgain(read, inventory.Status))
        {
            return;
        }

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
            : await prices.GetAsync(gameSlug, [.. inventory.Lines.Select(line => (line.MarketHashName, line.Quantity))], cancellationToken);
        read.Games = [.. read.Games, new MySteamItemsGameRead(gameSlug, inventory.Lines.Sum(line => line.Quantity), items)];
    }

    /// <summary>Whether Steam refused because of its limit: the visitor then keeps the place and is read after the pause.</summary>
    private bool MayBeAskedAgain(MySteamItemsRead read, SteamInventoryStatus status) =>
        status == SteamInventoryStatus.SourceUnavailable
        && pauses.IsPaused(SteamInventoryClient.ConnectorName, out _)
        && ++read.Refusals < options.Value.MaximumRefusals;

    private static MySteamItemsState ToState(SteamInventoryStatus status) => status switch
    {
        SteamInventoryStatus.PrivateInventory => MySteamItemsState.PrivateInventory,
        SteamInventoryStatus.NotFound => MySteamItemsState.NotFound,
        _ => MySteamItemsState.SteamUnavailable,
    };
}
