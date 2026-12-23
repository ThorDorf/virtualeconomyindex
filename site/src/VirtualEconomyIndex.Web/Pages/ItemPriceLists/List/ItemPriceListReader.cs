using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Reads a configured list, for the page and for the sitemap.</summary>
public sealed class ItemPriceListReader(IItemPriceListQuery query, IOptions<ItemPriceListOptions> options)
{
    /// <summary>Keeps the prices of the methods apart from the list in the cache; a slug has no colon.</summary>
    private const string MethodsSuffix = ":methods";

    public static string PathOf(string gameSlug, string listSlug) => $"/{gameSlug}/prices/{listSlug}/";

    /// <summary>The list, or null when it is not configured or the game does not exist.</summary>
    public async Task<ItemPriceListReadModel?> ReadAsync(string gameSlug, string listSlug, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.Games.TryGetValue(gameSlug, out var game) || !game.Lists.TryGetValue(listSlug, out var list))
        {
            return null;
        }

        return await QueryAsync(gameSlug, listSlug, [.. list.Items.Select(item => item.Name)], game, cancellationToken);
    }

    /// <summary>The prices of everything the training methods of a list use; null when the list compares no methods.</summary>
    public async Task<ItemPriceListReadModel?> ReadMethodPricesAsync(string gameSlug, string listSlug, CancellationToken cancellationToken)
    {
        var game = options.Value.Games[gameSlug];
        var methods = game.Lists[listSlug].Methods.Values;
        var names = methods.SelectMany(method => method.Groups).SelectMany(group => group.Items.Select(item => item.Name).Concat(group.Materials.Select(material => material.Name)))
            .Concat(methods.SelectMany(method => method.Recipes).SelectMany(recipe => recipe.Parts).Select(material => material.Name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return names.Count == 0 ? null : await QueryAsync(gameSlug, listSlug + MethodsSuffix, names, game, cancellationToken);
    }

    private Task<ItemPriceListReadModel?> QueryAsync(string gameSlug, string cacheSlug, List<string> names, ItemPriceListGameOptions game, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        return query.GetAsync(
            new ItemPriceListRequest(
                gameSlug,
                cacheSlug,
                names,
                Math.Max(settings.MaximumItems, names.Count),
                [.. game.VolumeSourceNames],
                settings.VolumeWindowDays,
                settings.MinimumTradedDays,
                settings.ChangeToleranceDays,
                game.ChangeWindowDays,
                settings.ChartItemCount),
            cancellationToken);
    }
}
