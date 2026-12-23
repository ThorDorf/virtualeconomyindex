using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Compares the training methods of a list, by recipe or by item, for the page of the list and for texts that quote it.</summary>
public sealed class ItemPriceListMethodComparer(
    ItemPriceListReader reader,
    ItemPriceListMethodComparisonBuilder methodComparisonBuilder,
    ItemPriceListRecipeComparisonBuilder recipeComparisonBuilder,
    IOptions<ItemPriceListOptions> options)
{
    /// <summary>The comparison, or null when the list does not exist, compares no methods or has no prices.</summary>
    public async Task<ItemPriceListMethodComparison?> CompareAsync(string gameSlug, string listSlug, CancellationToken cancellationToken) =>
        await reader.ReadAsync(gameSlug, listSlug, cancellationToken) is { } list
            ? await CompareAsync(gameSlug, listSlug, list, cancellationToken)
            : null;

    /// <summary>The comparison with the prices already read, or null for a list without methods or without prices for them.</summary>
    public async Task<ItemPriceListMethodComparison?> CompareAsync(string gameSlug, string listSlug, ItemPriceListReadModel list, CancellationToken cancellationToken)
    {
        var methodPrices = await reader.ReadMethodPricesAsync(gameSlug, listSlug, cancellationToken);
        return options.Value.Games[gameSlug].Lists[listSlug].Methods.Values.Any(method => method.Recipes.Count > 0)
            ? recipeComparisonBuilder.Build(gameSlug, listSlug, methodPrices)
            : methodComparisonBuilder.Build(gameSlug, listSlug, list, methodPrices);
    }

    /// <summary>
    /// One method with one item, up to a level; null when the list, the method or the item does not exist or has no price. A list of
    /// recipes has none.
    /// </summary>
    public async Task<ItemPriceListMethodCost?> FindCostAsync(string gameSlug, string listSlug, string methodKey, string itemSlug, int? level, CancellationToken cancellationToken) =>
        await reader.ReadAsync(gameSlug, listSlug, cancellationToken) is { } list
            ? methodComparisonBuilder.FindCost(gameSlug, listSlug, list, await reader.ReadMethodPricesAsync(gameSlug, listSlug, cancellationToken), methodKey, itemSlug, level)
            : null;
}
