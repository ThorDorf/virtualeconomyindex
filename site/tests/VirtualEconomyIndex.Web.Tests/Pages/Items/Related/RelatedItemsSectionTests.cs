using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.RarityBadge;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.Related;
using VirtualEconomyIndex.Web.Seo.LinkModules;
using VirtualEconomyIndex.Web.Tests.Components.TradingCard;
using VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;
using static VirtualEconomyIndex.Web.Tests.Pages.Items.Variant.VariantTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Related;

public sealed class RelatedItemsSectionTests
{
    [Fact]
    public async Task Each_group_has_its_own_heading_and_its_cards_link_to_the_item_pages()
    {
        var model = await BuildAsync(
            Related(ItemPageRelatedItemGroup.SameCollection, 1),
            Related(ItemPageRelatedItemGroup.SameCollection, 2),
            Related(ItemPageRelatedItemGroup.SameCategory, 3),
            Related(ItemPageRelatedItemGroup.SameCategory, 4),
            Related(ItemPageRelatedItemGroup.NearestPrice, 5),
            Related(ItemPageRelatedItemGroup.NearestPrice, 6));

        Assert.Equal("Related items", model.Heading);
        Assert.Equal(["More from The Phoenix Collection", "More Rifles", "Similar price"], model.Groups.Select(group => group.Heading));
        var card = model.Groups[0].Items[0];
        Assert.Equal("Item 1", card.Name);
        Assert.Equal("/cs2/items/item-1/", card.Url);
        Assert.Equal("picture-1", card.ImageKey);
        Assert.Equal(31.20m, card.Price);
        Assert.Equal(2.5m, card.ChangePercent);
        Assert.Equal(RarityGrade.Covert, card.Grade);
    }

    [Fact]
    public async Task A_group_with_one_item_is_left_out_and_without_groups_only_surprise_me_remains()
    {
        var model = await BuildAsync(
            Related(ItemPageRelatedItemGroup.SameCollection, 1),
            Related(ItemPageRelatedItemGroup.NearestPrice, 2),
            Related(ItemPageRelatedItemGroup.NearestPrice, 3));

        Assert.Equal("Similar price", Assert.Single(model.Groups).Heading);

        var empty = await BuildAsync(Related(ItemPageRelatedItemGroup.SameCollection, 1));
        Assert.Empty(empty.Groups);
        Assert.Equal("Find another item", empty.Heading);
        Assert.Equal("cs2", empty.GameSlug);
    }

    [Fact]
    public async Task A_similar_price_is_from_half_to_double()
    {
        // The item costs 31.20.
        var model = await BuildAsync(
            Related(ItemPageRelatedItemGroup.NearestPrice, 1, 15.59m),
            Related(ItemPageRelatedItemGroup.NearestPrice, 2, 15.60m),
            Related(ItemPageRelatedItemGroup.NearestPrice, 3, 62.40m),
            Related(ItemPageRelatedItemGroup.NearestPrice, 4, 62.41m));

        Assert.Equal(["Item 2", "Item 3"], Assert.Single(model.Groups).Items.Select(item => item.Name));
    }

    [Fact]
    public async Task Items_shown_elsewhere_are_taken_out_and_an_empty_group_goes()
    {
        var model = await BuildAsync(Related(ItemPageRelatedItemGroup.NearestPrice, 1), Related(ItemPageRelatedItemGroup.NearestPrice, 2));

        Assert.Equal("Item 2", Assert.Single(Assert.Single(model.Without(new HashSet<string> { "/cs2/items/item-1/" }).Groups).Items).Name);
        var empty = model.Without(new HashSet<string> { "/cs2/items/item-1/", "/cs2/items/item-2/" });
        Assert.Empty(empty.Groups);
        Assert.Equal("Find another item", empty.Heading);
    }

    [Fact]
    public async Task Trading_cards_are_drawn_and_a_group_with_something_else_is_not()
    {
        const string card = """{"cardName":"Umbreon","cardType":"Fire"}""";
        var first = Related(ItemPageRelatedItemGroup.NearestPrice, 1) with { AttributesJson = card };
        var second = Related(ItemPageRelatedItemGroup.NearestPrice, 2) with { AttributesJson = card };

        var model = await BuildAsync(first, second);

        var pockets = Assert.Single(model.Groups).Cards;
        Assert.Equal(["/cs2/items/item-1/", "/cs2/items/item-2/"], pockets.Select(pocket => pocket.Card.Url));
        Assert.Equal((31.20m, 2.5m), (pockets[0].Price, pockets[0].ChangePercent));
        Assert.Single(Assert.Single(model.Without(new HashSet<string> { "/cs2/items/item-1/" }).Groups).Cards);
        Assert.Empty(Assert.Single((await BuildAsync(first, Related(ItemPageRelatedItemGroup.NearestPrice, 2))).Groups).Cards);
    }

    private static async Task<RelatedItemsModel> BuildAsync(params ItemPageRelatedItemReadModel[] related)
    {
        var options = Options.Create(new LinkModuleOptions { MinimumCandidates = 2 });
        var section = new RelatedItemsSection(
            new LinkModuleBuilder(options, new AnchorTextRules(options), NullLogger<LinkModuleBuilder>.Instance),
            Localizer<RelatedItemsSection>(),
            new FakeItemPictureColour(),
            TradingCardFactoryFixture.Create("cs2"),
            Options.Create(new ItemPageOptions()));
        var item = StandardItem() with
        {
            Collections = [new ItemPageCollectionReadModel("The Phoenix Collection", "the-phoenix-collection", true)],
            RelatedItems = related,
        };

        return Assert.IsType<RelatedItemsModel>(await section.BuildModelAsync(Context(item, 2, isVariantPage: false), CancellationToken.None));
    }

    private static ItemPageRelatedItemReadModel Related(ItemPageRelatedItemGroup group, int identifier, decimal price = 31.20m) =>
        new(group, identifier, $"Item {identifier}", $"item-{identifier}", $"picture-{identifier}", null, Price(price, null), 2.5m, "Covert");
}
