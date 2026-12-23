using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>Puts names and prices to the lines of an inventory.</summary>
public sealed class MySteamItemsPrices(IOwnedItemsQuery query, IOptions<MySteamItemsOptions> options, TimeProvider timeProvider)
{
    /// <summary>The year that is summed up: this one, and all through January still the last one.</summary>
    public int Year => timeProvider.GetUtcNow().AddMonths(-1).Year;

    public async Task<IReadOnlyList<MySteamItemsItem>> GetAsync(string gameSlug, IReadOnlyList<(string Name, int Quantity)> lines, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var start = new DateOnly(Year, 1, 1);
        var known = await query.GetAsync(gameSlug, [.. lines.Select(line => line.Name)], start, start.AddDays(options.Value.StartDays - 1), cancellationToken);
        var items = new List<MySteamItemsItem>();
        foreach (var (marketName, quantity) in lines)
        {
            if (quantity > 0 && known.TryGetValue(marketName, out var item))
            {
                var name = HigherOrLowerItemName.Of(item.ItemName, item.VariantLabel, item.CategoryPath);
                items.Add(new MySteamItemsItem(name.Title, name.Kind, item.ImageSourceUrl, item.PagePath, quantity, item.Price, item.StartPrice, item.VariantPath));
            }
        }

        return items;
    }
}
