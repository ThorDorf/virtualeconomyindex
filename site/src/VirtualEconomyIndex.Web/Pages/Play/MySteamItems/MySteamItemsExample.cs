using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>The example of the empty page: made-up inventory, real items and prices. Drawn once a day and kept.</summary>
public sealed class MySteamItemsExample(IOptions<MySteamItemsOptions> options, TimeProvider timeProvider) : IDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private (DateOnly Day, byte[] Picture)? drawn;

    public void Dispose() => gate.Dispose();

    /// <summary>The picture, or null when none of its items has a price.</summary>
    public async Task<byte[]?> GetPictureAsync(MySteamItemsPrices prices, MySteamItemsPicture picture, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(prices);
        ArgumentNullException.ThrowIfNull(picture);

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (drawn is not { } kept || kept.Day != today)
            {
                var items = new List<MySteamItemsItem>();
                foreach (var game in options.Value.ExampleItems.GroupBy(item => item.GameSlug))
                {
                    items.AddRange(await prices.GetAsync(game.Key, [.. game.Select(item => (item.Name, item.Quantity))], cancellationToken));
                }

                if (items.Count == 0)
                {
                    return null;
                }

                drawn = kept = (today, await picture.DrawAsync(MySteamItemsSummary.Create(prices.Year, items, options.Value), cancellationToken));
            }

            return kept.Picture;
        }
        finally
        {
            gate.Release();
        }
    }
}
