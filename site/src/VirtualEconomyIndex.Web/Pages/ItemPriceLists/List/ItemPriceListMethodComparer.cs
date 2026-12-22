using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Reads the prices the training methods of a list use and compares them, by item or by recipe.</summary>
public sealed class ItemPriceListMethodComparer(
    ItemPriceListReader reader,
    ItemPriceListMethodComparisonBuilder methodComparisonBuilder,
    ItemPriceListRecipeComparisonBuilder recipeComparisonBuilder,
    IOptions<ItemPriceListOptions> options)
{
    /// <summary>The comparison, or null for a list without methods or without prices for them.</summary>
    public async Task<ItemPriceListMethodComparison?> CompareAsync(string gameSlug, string listSlug, ItemPriceListReadModel list, CancellationToken cancellationToken)
    {
        var methodPrices = await reader.ReadMethodPricesAsync(gameSlug, listSlug, cancellationToken);
        return options.Value.Games[gameSlug].Lists[listSlug].Methods.Values.Any(method => method.Recipes.Count > 0)
            ? recipeComparisonBuilder.Build(gameSlug, listSlug, methodPrices)
            : methodComparisonBuilder.Build(gameSlug, listSlug, list, methodPrices);
    }
}
