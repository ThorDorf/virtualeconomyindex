using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.RarityBadge;
using VirtualEconomyIndex.Web.Pages.Items.Related;
using VirtualEconomyIndex.Web.Seo.LinkModules;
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
        Assert.Equal(OwnPrice, card.Price);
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
    public async Task Similar_price_leaves_out_items_that_cost_more_than_twice_or_less_than_half()
    {
        var model = await BuildAsync(
            Related(ItemPageRelatedItemGroup.NearestPrice, 1, OwnPrice * 2.01m),
            Related(ItemPageRelatedItemGroup.NearestPrice, 2, OwnPrice * 2m),
            Related(ItemPageRelatedItemGroup.NearestPrice, 3, OwnPrice / 2m),
            Related(ItemPageRelatedItemGroup.NearestPrice, 4, OwnPrice * 0.49m));

        Assert.Equal(["Item 2", "Item 3"], Assert.Single(model.Groups).Items.Select(item => item.Name));
    }

    private static decimal OwnPrice
    {
        get
        {
            var item = StandardItem();
            return item.Variants.Single(variant => variant.Identifier == item.DefaultVariantIdentifier).ReferencePrice!.Amount;
        }
    }

    private static async Task<RelatedItemsModel> BuildAsync(params ItemPageRelatedItemReadModel[] related)
    {
        var options = Options.Create(new LinkModuleOptions { MinimumCandidates = 2 });
        var section = new RelatedItemsSection(
            new LinkModuleBuilder(options, new AnchorTextRules(options), NullLogger<LinkModuleBuilder>.Instance),
            Options.Create(new ItemsRelatedOptions { SimilarPriceMaximumRatio = 2m }),
            Localizer<RelatedItemsSection>());
        var item = StandardItem() with
        {
            Collections = [new ItemPageCollectionReadModel("The Phoenix Collection", "the-phoenix-collection", true)],
            RelatedItems = related,
        };

        return Assert.IsType<RelatedItemsModel>(await section.BuildModelAsync(Context(item, 2, isVariantPage: false), CancellationToken.None));
    }

    private static ItemPageRelatedItemReadModel Related(ItemPageRelatedItemGroup group, int identifier, decimal? price = null) =>
        new(group, identifier, $"Item {identifier}", $"item-{identifier}", $"picture-{identifier}", null, Price(price ?? OwnPrice, null), 2.5m, "Covert");
}
