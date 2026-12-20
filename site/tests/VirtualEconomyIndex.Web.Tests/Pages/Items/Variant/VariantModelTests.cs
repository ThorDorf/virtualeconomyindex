using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Pages.Support;
using static VirtualEconomyIndex.Web.Tests.Pages.Items.Variant.VariantTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;

public sealed class VariantModelTests
{
    private const string FieldTestedPath = "/cs2/items/ak-47-redline/field-tested/";

    private static Task<IActionResult> GetAsync(VirtualEconomyIndex.Web.Pages.Items.Variant.VariantModel model, string variantSlug = "field-tested") =>
        model.OnGetAsync("cs2", "ak-47-redline", variantSlug, null, CancellationToken.None);

    [Fact]
    public async Task An_unknown_variant_is_not_found()
    {
        var model = CreateModel(null, StandardItem());

        Assert.IsType<NotFoundResult>(await GetAsync(model, "unknown"));
    }

    [Fact]
    public async Task A_variant_the_item_does_not_list_is_not_found()
    {
        var item = StandardItem();
        var page = VariantPage(MakeItem(MakeVariant(99, "souvenir", "Souvenir", null)), 99, IndexState.NoIndex);

        Assert.IsType<NotFoundResult>(await GetAsync(CreateModel(page, item), "souvenir"));
    }

    [Fact]
    public async Task An_unknown_range_is_not_found_without_a_query()
    {
        var item = StandardItem();
        var model = CreateModel(VariantPage(item, 2, IndexState.NoIndex), item);

        Assert.IsType<NotFoundResult>(await model.OnGetAsync("cs2", "ak-47-redline", "field-tested", "1-year", CancellationToken.None));
    }

    [Theory]
    [InlineData(IndexState.NoIndex)]
    [InlineData(IndexState.Indexable)]
    [InlineData(IndexState.Hidden)]
    public async Task The_index_state_comes_from_the_variant_page_and_the_canonical_is_the_variants_own_path(IndexState state)
    {
        var item = StandardItem();
        var model = CreateModel(VariantPage(item, 2, state, Row("Skinport", 31.20m)), item);

        Assert.IsType<PageResult>(await GetAsync(model));

        Assert.Equal(state, model.Metadata.IndexState);
        Assert.Equal(FieldTestedPath, model.Metadata.CanonicalPath);
    }

    [Fact]
    public async Task The_heading_title_and_breadcrumb_name_the_item_and_the_variant()
    {
        var item = StandardItem();
        var model = CreateModel(VariantPage(item, 2, IndexState.NoIndex, Row("Skinport", 31.20m)), item);

        await GetAsync(model);

        Assert.Equal("AK-47 | Redline (Field-Tested)", model.Body.Heading);
        Assert.StartsWith("AK-47 | Redline (Field-Tested) Price", model.Metadata.Title, StringComparison.Ordinal);
        Assert.InRange(model.Metadata.Description.Length, 120, 155);
        Assert.Equal(
            [("Home", "/"), ("Counter-Strike 2", "/cs2/"), ("Rifles", "/cs2/rifles/"), ("AK-47 | Redline", "/cs2/items/ak-47-redline/"), ("Field-Tested", null)],
            model.Metadata.Breadcrumb.Select(entry => (entry.Text, entry.Path)));
        Assert.Equal(WebPageTypes.Variant, model.ViewData[LayoutViewDataKeys.PageType]);
        Assert.Equal("cs2", model.ViewData[LayoutViewDataKeys.CurrentGameSlug]);
        Assert.Equal(["game:1", "item:7", "prices:1"], model.Metadata.CacheTags.Order());
        Assert.Equal(FieldTestedPath, model.Body.CurrentVariantUrl);
    }

    [Fact]
    public async Task The_body_shows_the_variants_own_price_and_comparison_rows_and_both_sections()
    {
        var item = StandardItem();
        var model = CreateModel(VariantPage(item, 2, IndexState.NoIndex, Row("Skinport", 31.20m), Row("DMarket", 31.52m)), item);

        await GetAsync(model);

        Assert.True(model.Body.HasCurrentPrice);
        Assert.Equal(31.20m, model.Body.CheapestPrice);
        Assert.Equal(["Skinport", "DMarket"], model.Body.Offers.Select(offer => offer.Name));
        Assert.Equal([300, 750], model.Body.Sections.Select(section => section.Order));
    }

    [Fact]
    public async Task An_indexable_variant_with_a_price_gives_the_product_the_full_facts()
    {
        var item = StandardItem();
        var productBuilder = new FakeProductNodeBuilder();
        var model = CreateModel(VariantPage(item, 2, IndexState.Indexable, Row("Skinport", 31.20m), Row("DMarket", 31.52m)), item, productBuilder);

        await GetAsync(model);

        var facts = productBuilder.Facts!;
        Assert.Equal("AK-47 | Redline (Field-Tested)", facts.Name);
        Assert.Equal(FieldTestedPath, facts.Path);
        Assert.Equal(31.20m, facts.LowestPrice);
        Assert.Equal(31.52m, facts.HighestPrice);
        Assert.Equal(1200, facts.OfferCount);
        Assert.Equal(["Counter-Strike 2", "Rifles", "AK-47 | Redline"], facts.CategoryTrail);
        Assert.Contains(model.Metadata.StructuredData, node => node["@type"]!.GetValue<string>() == "Product");
    }

    [Fact]
    public async Task A_noindex_variant_or_one_without_a_current_price_gives_the_product_no_price()
    {
        var item = StandardItem();

        var noIndexBuilder = new FakeProductNodeBuilder();
        await GetAsync(CreateModel(VariantPage(item, 2, IndexState.NoIndex, Row("Skinport", 31.20m)), item, noIndexBuilder));
        Assert.Null(noIndexBuilder.Facts!.LowestPrice);

        var noPriceBuilder = new FakeProductNodeBuilder();
        var noPriceModel = CreateModel(VariantPage(item, 3, IndexState.Indexable), item, noPriceBuilder);
        await GetAsync(noPriceModel, "battle-scarred");
        Assert.Null(noPriceBuilder.Facts!.LowestPrice);
        Assert.DoesNotContain(noPriceModel.Metadata.StructuredData, node => node["@type"]!.GetValue<string>() == "Product");
        Assert.False(noPriceModel.Body.HasCurrentPrice);
    }

    [Fact]
    public async Task The_product_image_is_the_item_image_on_this_site_or_else_the_default_social_image()
    {
        var item = StandardItem();

        var local = new FakeProductNodeBuilder();
        await GetAsync(CreateModel(VariantPage(item, 2, IndexState.Indexable, Row("Skinport", 31.20m)), item, local, imageUrl: "/images/items/ak.webp"));
        Assert.Equal("/images/items/ak.webp", local.Facts!.ImagePath);

        var hotLinked = new FakeProductNodeBuilder();
        await GetAsync(CreateModel(VariantPage(item, 2, IndexState.Indexable, Row("Skinport", 31.20m)), item, hotLinked, imageUrl: "https://cdn.example/ak.png"));
        Assert.Equal(new VirtualEconomyIndex.Web.Seo.Metadata.SeoOptions().DefaultSocialImagePath, hotLinked.Facts!.ImagePath);
    }
}
