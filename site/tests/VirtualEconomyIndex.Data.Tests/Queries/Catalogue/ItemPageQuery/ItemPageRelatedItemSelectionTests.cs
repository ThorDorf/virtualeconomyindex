using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

public sealed class ItemPageRelatedItemSelectionTests
{
    private static readonly int[] SameCollectionIdentifiers = [1, 2, 5, 6, 7];
    private static readonly int[] NearestPriceIdentifiers = [5, 3, 8, 9, 10];

    [Fact]
    public void TakesFourTwoAndTwoSkippingItemsAlreadyTaken()
    {
        var rows = new List<ItemPageRelatedItemRow>();
        rows.AddRange(Enumerable.Range(1, 4).Select(identifier => Row(1, identifier)));
        rows.AddRange(SameCollectionIdentifiers.Select(identifier => Row(2, identifier)));
        rows.AddRange(NearestPriceIdentifiers.Select(identifier => Row(3, identifier)));

        var selected = ItemPageQuery.SelectRelatedItems(rows);

        Assert.Equal([1, 2, 3, 4, 5, 6, 8, 9], selected.Select(item => item.Identifier));
    }

    [Fact]
    public void FewerCandidatesGiveFewerItems()
    {
        var selected = ItemPageQuery.SelectRelatedItems([Row(1, 1), Row(3, 1), Row(3, 2)]);

        Assert.Equal([1, 2], selected.Select(item => item.Identifier));
    }

    [Fact]
    public void ReferencePriceIsInDollarsWithoutMarketplace()
    {
        var row = new ItemPageRelatedItemRow
        {
            Group = 1,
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

    private static ItemPageRelatedItemRow Row(int group, int identifier) =>
        new() { Group = group, Identifier = identifier, Name = $"Item {identifier}", Slug = $"item-{identifier}" };
}
