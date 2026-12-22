using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Reads a configured list, for the page and for the sitemap.</summary>
public sealed class ItemPriceListReader(IItemPriceListQuery query, IOptions<ItemPriceListOptions> options)
{
    public static string PathOf(string gameSlug, string listSlug) => $"/{gameSlug}/prices/{listSlug}/";

    /// <summary>The list, or null when it is not configured or the game does not exist.</summary>
    public async Task<ItemPriceListReadModel?> ReadAsync(string gameSlug, string listSlug, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.Games.TryGetValue(gameSlug, out var game) || !game.Lists.TryGetValue(listSlug, out var list))
        {
            return null;
        }

        return await query.GetAsync(
            new ItemPriceListRequest(
                gameSlug,
                listSlug,
                [.. list.Items.Select(item => item.Name)],
                settings.MaximumItems,
                [.. game.VolumeSourceNames],
                settings.VolumeWindowDays,
                settings.MinimumTradedDays,
                settings.ChangeToleranceDays,
                game.ChangeWindowDays,
                settings.ChartItemCount),
            cancellationToken);
    }
}
