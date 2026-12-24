using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.SteamInventory;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>Reads one player from Steam, one request per call: first which games there are, then each of them.</summary>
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

        if (read.GameSlugs is null)
        {
            var overview = await client.ReadOverviewAsync(read.SteamIdentifier, read.Profile?.ProfileName, cancellationToken);
            if (MayBeAskedAgain(read, overview.Status))
            {
                return;
            }

            if (overview.Status != SteamInventoryStatus.Done)
            {
                read.State = ToState(overview.Status);
                return;
            }

            (read.SteamIdentifier, read.GameSlugs) = (overview.SteamIdentifier, overview.GameSlugs);
        }
        else
        {
            await ReadNextGameAsync(read, prices, cancellationToken);
        }

        if (read.State == MySteamItemsState.Reading && (read.IsIncomplete || read.Games.Count == read.GameSlugs.Count))
        {
            Finish(read);
        }
    }

    /// <summary>Adds up what was read. From here on the result is kept for a while.</summary>
    public void Finish(MySteamItemsRead read)
    {
        ArgumentNullException.ThrowIfNull(read);
        read.Summary = MySteamItemsSummary.Create(read.Games.SelectMany(game => game.Items), options.Value);
        read.ExpiresAt = timeProvider.GetUtcNow().AddMinutes(options.Value.KeepMinutes);
        read.State = MySteamItemsState.Done;
    }

    private async Task ReadNextGameAsync(MySteamItemsRead read, MySteamItemsPrices prices, CancellationToken cancellationToken)
    {
        var gameSlug = read.GameSlugs![read.Games.Count];
        var inventory = await client.FetchAsync(read.SteamIdentifier!, gameSlug, cancellationToken);
        if (MayBeAskedAgain(read, inventory.Status))
        {
            return;
        }

        if (inventory.Status != SteamInventoryStatus.Done)
        {
            // What is there already is worth showing; the page says that the rest is missing.
            read.IsIncomplete = true;
            if (read.Games.Count == 0)
            {
                read.State = ToState(inventory.Status);
            }

            return;
        }

        var items = await prices.GetAsync(gameSlug, [.. inventory.Lines.Select(line => (line.MarketHashName, line.Quantity))], cancellationToken);
        read.Games = [.. read.Games, new MySteamItemsGameRead(gameSlug, items)];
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
