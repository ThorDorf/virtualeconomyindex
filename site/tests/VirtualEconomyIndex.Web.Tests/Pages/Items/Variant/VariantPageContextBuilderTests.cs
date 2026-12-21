using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Pages.Items.Variant;
using static VirtualEconomyIndex.Web.Tests.Pages.Items.Variant.VariantTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;

public sealed class VariantPageContextBuilderTests
{
    [Fact]
    public void The_context_selects_the_visited_variant_and_takes_its_comparison_rows_from_the_variant_page()
    {
        var item = StandardItem();
        var itemContext = Context(item, 1, isVariantPage: false);
        var page = VariantPage(item, 2, IndexState.NoIndex, Row("Skinport", 31.20m), Row("DMarket", 31.52m));

        var context = VariantPageContextBuilder.Build(itemContext, page);

        Assert.NotNull(context);
        Assert.True(context.IsVariantPage);
        Assert.Equal("field-tested", context.SelectedVariant!.Slug);
        Assert.Equal(2, context.Comparison!.VariantIdentifier);
        Assert.Equal(["Skinport", "DMarket"], context.Comparison.Rows.Select(row => row.MarketplaceName));
        Assert.Same(item, context.Item);
    }

    [Fact]
    public void A_variant_the_item_read_model_does_not_list_gives_no_context()
    {
        var item = StandardItem();
        var otherItem = MakeItem(MakeVariant(99, "souvenir", "Souvenir", null));
        var page = VariantPage(otherItem, 99, IndexState.NoIndex);

        Assert.Null(VariantPageContextBuilder.Build(Context(item, 1, isVariantPage: false), page));
    }
}
