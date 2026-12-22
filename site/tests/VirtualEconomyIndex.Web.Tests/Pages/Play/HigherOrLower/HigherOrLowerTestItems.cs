using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Tests.Pages.Play.HigherOrLower;

internal static class HigherOrLowerTestItems
{
    public static HigherOrLowerItemReadModel Item(int variantIdentifier, decimal closePrice) =>
        new(variantIdentifier, "Item " + variantIdentifier, "Field-Tested", "image-key-" + variantIdentifier, closePrice, $"/cs2/items/item-{variantIdentifier}/");

    /// <summary>Items whose prices rise by a tenth each, from one dollar.</summary>
    public static IReadOnlyList<HigherOrLowerItemReadModel> Many(int count)
    {
        var items = new List<HigherOrLowerItemReadModel>(count);
        var price = 1m;
        for (var variantIdentifier = 1; variantIdentifier <= count; variantIdentifier++)
        {
            items.Add(Item(variantIdentifier, decimal.Round(price, 2)));
            price *= 1.1m;
        }

        return items;
    }

    public static HigherOrLowerItemsReadModel ReadModel(DateOnly priceDate, int count = 60) => new(1, priceDate, Many(count));
}
