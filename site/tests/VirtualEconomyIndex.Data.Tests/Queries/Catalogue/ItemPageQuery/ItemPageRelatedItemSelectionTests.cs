using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

public sealed class ItemPageRelatedItemSelectionTests
{
    [Fact]
    public void TakesEightOfTheCollectionThenSixOfTheWeaponThenSixNearestInPriceSkippingItemsAlreadyTaken()
    {
        var rows = new List<ItemPageRelatedItemRow>();
        rows.AddRange(Enumerable.Range(1, 8).Select(identifier => Row(ItemPageRelatedItemGroup.SameCollection, identifier)));
        rows.AddRange(Enumerable.Range(7, 14).Select(identifier => Row(ItemPageRelatedItemGroup.SameCategory, identifier)));
        rows.AddRange(Enumerable.Range(13, 20).Select(identifier => Row(ItemPageRelatedItemGroup.NearestPrice, identifier)));

        var selected = ItemPageQuery.SelectRelatedItems(rows);

        Assert.Equal(Enumerable.Range(1, 20), selected.Select(item => item.Identifier));
        Assert.Equal(8, selected.Count(item => item.Group == ItemPageRelatedItemGroup.SameCollection));
        Assert.Equal(6, selected.Count(item => item.Group == ItemPageRelatedItemGroup.SameCategory));
        Assert.Equal(6, selected.Count(item => item.Group == ItemPageRelatedItemGroup.NearestPrice));
    }

    [Fact]
    public void FewerCandidatesGiveFewerItems()
    {
        var selected = ItemPageQuery.SelectRelatedItems(
            [Row(ItemPageRelatedItemGroup.SameCollection, 1), Row(ItemPageRelatedItemGroup.NearestPrice, 1), Row(ItemPageRelatedItemGroup.NearestPrice, 2)]);

        Assert.Equal([1, 2], selected.Select(item => item.Identifier));
    }

    [Fact]
    public void ReferencePriceIsInDollarsWithoutMarketplace()
    {
        var row = new ItemPageRelatedItemRow
        {
            Group = ItemPageRelatedItemGroup.SameCollection,
            Identifier = 7,
            Name = "Item",
            Slug = "item",
            ReferencePrice = 1.25m,
            CalculatedAtUtc = new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Unspecified),
        };

        var price = Assert.Single(ItemPageQuery.SelectRelatedItems([row])).ReferencePrice;

        Assert.NotNull(price);
        Assert.Equal(1.25m, price.Amount);
        Assert.Equal("USD", price.CurrencyCode);
        Assert.Null(price.MarketplaceSlug);
        Assert.Equal(DateTimeKind.Utc, price.ObservedAtUtc.Kind);
    }

    private static ItemPageRelatedItemRow Row(ItemPageRelatedItemGroup group, int identifier) =>
        new() { Group = group, Identifier = identifier, Name = $"Item {identifier}", Slug = $"item-{identifier}" };
}
