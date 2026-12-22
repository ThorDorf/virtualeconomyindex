using System.Net;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>Each check of <see cref="PageTypeChecks"/> with a passing and a failing page.</summary>
public sealed class PageTypeChecksTests
{
    [Fact]
    public void Valid_pages_of_each_type_pass_every_check()
    {
        Assert.Empty(CrawlPageFixture.FailingRules(CrawlPageFixture.Item()));
        Assert.Empty(CrawlPageFixture.FailingRules(CrawlPageFixture.UnreleasedVariant()));
        Assert.Empty(CrawlPageFixture.FailingRules(CrawlPageFixture.VariantWithProduct(CrawlPageFixture.ProductNode)));
        Assert.Empty(CrawlPageFixture.FailingRules(CrawlPageFixture.List()));
        Assert.Empty(CrawlPageFixture.FailingRules(CrawlPageFixture.SecondListPage()));
    }

    [Fact]
    public void Section_headings_in_another_order_fail()
    {
        var html = CrawlPageFixture.Html(CrawlPageFixture.ItemPath)
            .Replace("<h2>Price history</h2>", "<h2>Variants</h2><h2>Unlisted</h2><h2>Price history</h2>", StringComparison.Ordinal);

        Assert.Equal([nameof(PageTypeChecks.HeadingOrder)], CrawlPageFixture.FailingRules(CrawlPageFixture.Item(html)));
    }

    [Fact]
    public void An_item_page_with_a_product_node_fails()
    {
        var html = CrawlPageFixture.Html(CrawlPageFixture.ItemPath, nodes: CrawlPageFixture.ProductNode);

        Assert.Equal([nameof(PageTypeChecks.ProductMarkup)], CrawlPageFixture.FailingRules(CrawlPageFixture.Item(html)));
    }

    [Theory]
    [InlineData("AggregateOffer", "Offer")]
    [InlineData("USD", "EUR")]
    public void A_variant_product_with_a_wrong_offer_fails(string text, string replacement)
    {
        var page = CrawlPageFixture.VariantWithProduct(CrawlPageFixture.ProductNode.Replace(text, replacement, StringComparison.Ordinal));

        Assert.Equal([nameof(PageTypeChecks.ProductMarkup)], CrawlPageFixture.FailingRules(page));
    }

    [Fact]
    public void A_variant_product_with_a_rating_fails()
    {
        var page = CrawlPageFixture.VariantWithProduct(
            CrawlPageFixture.ProductNode.Replace("\"offers\"", "\"aggregateRating\":{},\"offers\"", StringComparison.Ordinal));

        Assert.NotEmpty(PageTypeChecks.ProductMarkup(page));
    }

    [Fact]
    public void An_unreleased_variant_in_a_sitemap_fails()
    {
        var page = CrawlPageFixture.UnreleasedVariant() with { SitemapFiles = ["/sitemaps/variants.xml"] };

        Assert.Equal([nameof(PageTypeChecks.UnreleasedVariant)], CrawlPageFixture.FailingRules(page));
    }

    [Fact]
    public void An_unreleased_variant_whose_canonical_is_the_item_fails()
    {
        var html = CrawlPageFixture.Html(CrawlPageFixture.ItemPath, "noindex, follow");

        Assert.NotEmpty(PageTypeChecks.UnreleasedVariant(CrawlPageFixture.UnreleasedVariant(html)));
    }

    [Fact]
    public void An_unreleased_variant_that_may_be_indexed_fails()
    {
        var html = CrawlPageFixture.Html(CrawlPageFixture.VariantPath);

        Assert.NotEmpty(PageTypeChecks.UnreleasedVariant(CrawlPageFixture.UnreleasedVariant(html)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void A_list_with_a_wrong_number_of_entries_fails(int entryCount)
    {
        Assert.Equal([nameof(PageTypeChecks.ItemListMarkup)], CrawlPageFixture.FailingRules(CrawlPageFixture.List(entryCount)));
    }

    [Fact]
    public void A_list_without_an_item_list_fails()
    {
        var page = CrawlPageFixture.Page(CrawlPageFixture.ListPath, CrawlPageFixture.Html(CrawlPageFixture.ListPath));

        Assert.Equal([nameof(PageTypeChecks.ItemListMarkup)], CrawlPageFixture.FailingRules(page));
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, null, HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.MovedPermanently, "/cs2/", HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.MovedPermanently, CrawlPageFixture.ListPath, HttpStatusCode.OK)]
    public void A_wrong_answer_to_a_page_number_fails(HttpStatusCode firstPage, string? location, HttpStatusCode beyondLastPage)
    {
        var page = CrawlPageFixture.List() with { Pagination = new PaginationProbe(firstPage, location, 4, beyondLastPage) };

        Assert.Equal([nameof(PageTypeChecks.Pagination)], CrawlPageFixture.FailingRules(page));
    }

    [Fact]
    public void A_second_page_without_its_number_in_the_title_fails()
    {
        Assert.Equal([nameof(PageTypeChecks.LaterPage)], CrawlPageFixture.FailingRules(CrawlPageFixture.SecondListPage(titleSuffix: string.Empty)));
    }

    [Fact]
    public void A_second_page_whose_canonical_is_the_first_page_fails()
    {
        Assert.NotEmpty(PageTypeChecks.LaterPage(CrawlPageFixture.SecondListPage(canonicalPath: CrawlPageFixture.ListPath)));
    }
}
