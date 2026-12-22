using System.Net;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Item;

/// <summary>The item page against the sample database (task WEB-020 step 5, convention W12 b).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ItemPageIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string RedlinePath = "/cs2/items/ak-47-redline/";

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await fixture.ResetAsync();

    [Fact]
    public async Task The_multi_variant_item_page_is_a_public_page_with_prices_variants_and_marketplaces()
    {
        await fixture.SetVariantStateAsync("field-tested", IndexState.NoIndex);
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(RedlinePath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, RedlinePath, "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("AK-47 | Redline", document.QuerySelector("h1")!.TextContent.Trim());
        Assert.NotNull(document.QuerySelector(".price-display--large data.price-display__value"));
        Assert.NotNull(document.QuerySelector("table.variant-selector"));
        await BreadcrumbAssertions.AssertLinksOnlyServedPagesAsync(client, document);
        var rows = document.QuerySelectorAll(".marketplace-comparison-table tbody tr");
        Assert.NotEmpty(rows);
        // The sentence stands with the label: always when a link earns a commission, never without one.
        Assert.Equal(document.QuerySelector(".affiliate-label") is not null, document.QuerySelector("p.affiliate-disclosure") is not null);
        Assert.Equal("Field-Tested, median of the lowest asks", document.QuerySelector(".product-hero__basis")!.TextContent);
        // Field-Tested has no page of its own in the sample data, so its price stands without a link.
        Assert.DoesNotContain(document.QuerySelectorAll(".variant-selector a"), link => link.GetAttribute("href") == "/cs2/items/ak-47-redline/field-tested/");
        Assert.All(document.QuerySelectorAll(".marketplace-comparison-table a.button"), link => Assert.StartsWith("/go/", link.GetAttribute("href"), StringComparison.Ordinal));
        Assert.DoesNotContain("\"Product\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_page_whose_index_state_is_no_index_answers_noindex_follow()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/cs2/items/sticker-crown-foil/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, "/cs2/items/sticker-crown-foil/", "noindex, follow", "public");
    }

    [Theory]
    [InlineData("/cs2/items/charm-lil-ava/")]
    [InlineData("/cs2/items/no-such-item/")]
    [InlineData("/cs2/items/ak-47-redline/?range=1-year")]
    public async Task A_hidden_or_unknown_item_or_an_unknown_range_is_a_404(string path)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
