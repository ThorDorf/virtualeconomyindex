using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.ItemSuggestions;

/// <summary>Answers an item page with one default variant per item slug it was given, and <c>null</c> for any other slug.</summary>
internal sealed class FakeItemPageQuery(IReadOnlyDictionary<string, string> defaultVariantSlugOfItemSlug) : IItemPageQuery
{
    public Task<ItemPageReadModel?> GetAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken)
    {
        if (!defaultVariantSlugOfItemSlug.TryGetValue(itemSlug, out var variantSlug))
        {
            return Task.FromResult<ItemPageReadModel?>(null);
        }

        var variant = new ItemPageVariantReadModel(7, variantSlug, "Label", null, null, null, 0, null, null, null, null, null, 0, 0m);
        var game = new ItemPageGameReadModel(1, gameSlug, "Counter-Strike 2", "CS2");
        var item = new ItemPageItemReadModel(1, "Item", itemSlug, null, null, null, null, ItemStatus.Active, "class", ItemClassTemplate.Item, null, null, null);
        var page = new ItemPageReadModel(game, item, IndexState.Indexable, [], 7, [variant], [], [], [], []);
        return Task.FromResult<ItemPageReadModel?>(page);
    }
}
