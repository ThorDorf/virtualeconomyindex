using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.Items.Item;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceGuess;

/// <summary>One version of an item as the daily games know it. Its price is the one the visitor is asked about.</summary>
public static class PriceGuessItem
{
    public static HigherOrLowerItemReadModel Of(ItemPageReadModel item, ItemPageVariantReadModel variant, decimal price)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(variant);
        return new HigherOrLowerItemReadModel(variant.Identifier, item.Item.Name, variant.Label, item.Item.ImageSourceUrl, ClosePrice: price, ItemPageBodyBuilder.ItemPath(item.Game.Slug, item.Item.Slug));
    }
}
