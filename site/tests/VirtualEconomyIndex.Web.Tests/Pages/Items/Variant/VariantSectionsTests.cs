using Microsoft.Extensions.Logging.Abstractions;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.Variant;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;
using static VirtualEconomyIndex.Web.Tests.Pages.Items.Variant.VariantTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;

public sealed class VariantSectionsTests
{
    private static OtherVariantsSection CreateOtherVariantsSection() => new(DisplayFormatterFactory.Create(), Localizer<OtherVariantsSection>());

    [Fact]
    public async Task Other_variants_is_omitted_on_the_item_page()
    {
        var context = Context(StandardItem(), 2, isVariantPage: false);

        Assert.Null(await CreateOtherVariantsSection().BuildModelAsync(context, CancellationToken.None));
    }

    [Fact]
    public async Task Other_variants_lists_every_variant_with_the_current_one_as_plain_text_and_the_others_linked()
    {
        var model = Assert.IsType<OtherVariantsModel>(await CreateOtherVariantsSection().BuildModelAsync(Context(StandardItem(), 2), CancellationToken.None));

        Assert.Equal("Other variants", model.Heading);
        Assert.Equal(["Variant", "Reference price", "30 days", "Listings", "Liquidity score"], model.Columns.Select(column => column.Header));
        Assert.Equal(["Factory New", "Field-Tested", "Battle-Scarred"], model.Rows.Select(row => row.Label));
        Assert.Equal(
            ["/cs2/items/ak-47-redline/factory-new/", null, "/cs2/items/ak-47-redline/battle-scarred/"],
            model.Rows.Select(row => row.Path));
        Assert.Equal([false, true, false], model.Rows.Select(row => row.IsCurrent));
    }

    [Fact]
    public async Task Other_variants_gives_a_variant_whose_page_is_not_served_no_link()
    {
        var item = MakeItem(
            MakeVariant(1, "factory-new", "Factory New", Price(60m)) with { IsPageServed = false },
            MakeVariant(2, "field-tested", "Field-Tested", Price(31.20m)));

        var model = Assert.IsType<OtherVariantsModel>(await CreateOtherVariantsSection().BuildModelAsync(Context(item, 2), CancellationToken.None));

        Assert.Null(model.Rows[0].Path);
        Assert.False(model.Rows[0].IsCurrent);
    }

    [Fact]
    public async Task Other_variants_prints_the_change_listings_and_liquidity_and_the_missing_value_when_there_is_none()
    {
        var model = Assert.IsType<OtherVariantsModel>(await CreateOtherVariantsSection().BuildModelAsync(Context(StandardItem(), 2), CancellationToken.None));

        var fieldTested = model.Rows[1];
        Assert.Equal("\u22124.1%", fieldTested.ChangeText);
        Assert.Equal("1,200", fieldTested.ListingsText);
        Assert.Equal("70", fieldTested.LiquidityText);
        Assert.Equal(31.20m, fieldTested.ReferenceAmount);

        var battleScarred = model.Rows[2];
        Assert.Equal("\u2014", battleScarred.ChangeText);
        Assert.Null(battleScarred.LiquidityText);
    }

    [Fact]
    public async Task Other_variants_sits_at_order_750_and_the_parent_link_at_300()
    {
        Assert.Equal(750, CreateOtherVariantsSection().Order);
        Assert.Equal(300, new ParentItemLinkSection(Localizer<ParentItemLinkSection>()).Order);
        await Task.CompletedTask;
    }

    [Fact]
    public async Task The_parent_link_names_the_item_and_points_to_its_page_and_is_omitted_on_the_item_page()
    {
        var section = new ParentItemLinkSection(Localizer<ParentItemLinkSection>());

        var model = Assert.IsType<ParentItemLinkModel>(await section.BuildModelAsync(Context(StandardItem(), 2), CancellationToken.None));
        Assert.Equal("AK-47 | Redline", model.ItemName);
        Assert.Equal("/cs2/items/ak-47-redline/", model.ItemPath);
        Assert.Equal("Variant of", model.LeadText);

        Assert.Null(await section.BuildModelAsync(Context(StandardItem(), 2, isVariantPage: false), CancellationToken.None));
    }

    [Fact]
    public async Task Both_sections_are_returned_by_the_section_host_in_order()
    {
        var loader = new PageSectionLoader<ItemPageContext>(
            [CreateOtherVariantsSection(), new ParentItemLinkSection(Localizer<ParentItemLinkSection>())],
            NullLogger<PageSectionLoader<ItemPageContext>>.Instance);

        var rendered = await loader.LoadAsync(Context(StandardItem(), 2), CancellationToken.None);

        Assert.Equal([300, 750], rendered.Select(section => section.Order));
    }
}
