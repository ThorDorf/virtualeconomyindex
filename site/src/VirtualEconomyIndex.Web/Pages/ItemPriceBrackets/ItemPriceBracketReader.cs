using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceBrackets;

/// <summary>Reads a configured list, for its page, the links to it and the sitemap.</summary>
public sealed class ItemPriceBracketReader(IItemListQuery query, IOptions<ItemPriceBracketOptions> options)
{
    /// <summary>Leaves out the items without a price.</summary>
    private const decimal AnyPrice = 0m;

    /// <summary>The list, or null when it is not configured or holds too few items.</summary>
    public async Task<ItemPriceBracketContent?> ReadAsync(string gameSlug, string listSlug, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.Games.TryGetValue(gameSlug, out var lists) || !lists.TryGetValue(listSlug, out var definition))
        {
            return null;
        }

        var list = await query.GetAsync(
            gameSlug,
            definition.CategoryPath,
            new ItemListFilter(null, AnyPrice, definition.MaximumPrice) { IsFixed = true },
            definition.MaximumPrice is null ? ItemListSort.PriceAscending : ItemListSort.PriceDescending,
            new PagedRequest(1, settings.ItemCount),
            cancellationToken);
        return list?.Category is { } category && list.Items.Count >= settings.MinimumItemCount
            ? new ItemPriceBracketContent(list.Game, category, definition, list.Items, list.TotalCount)
            : null;
    }
}
