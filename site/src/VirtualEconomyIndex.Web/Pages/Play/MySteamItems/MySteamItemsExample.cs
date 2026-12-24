using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>The example of the empty page: made-up inventory, real items and prices. Put together once a day.</summary>
public sealed class MySteamItemsExample(IOptions<MySteamItemsOptions> options) : IDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private MySteamItemsCard? kept;

    public void Dispose() => gate.Dispose();

    /// <summary>What the picture says, or null when none of its items can be sold.</summary>
    public async Task<MySteamItemsCard?> GetAsync(MySteamItemsPrices prices, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(prices);
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (kept?.Day != prices.Today)
            {
                var items = new List<MySteamItemsItem>();
                foreach (var game in options.Value.ExampleItems.GroupBy(item => item.GameSlug))
                {
                    items.AddRange(await prices.GetAsync(game.Key, [.. game.Select(item => (item.Name, item.Quantity))], cancellationToken));
                }

                var card = MySteamItemsCard.Create(prices.Today, MySteamItemsSummary.Create(items, options.Value), options.Value);
                kept = card.Items.Count == 0 ? null : card;
            }

            return kept;
        }
        finally
        {
            gate.Release();
        }
    }
}
