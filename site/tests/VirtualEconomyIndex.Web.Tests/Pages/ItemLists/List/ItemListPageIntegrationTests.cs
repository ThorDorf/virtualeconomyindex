using System.Net;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.ItemLists.List;

/// <summary>The item list pages against the sample database (task WEB-019, convention W12 b).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ItemListPageIntegrationTests(DatabaseFixture fixture)
{
    private const string Robots = "index, follow, max-image-preview:large";

    [Theory]
    [InlineData("/cs2/rifles/", "/cs2/rifles/")]
    [InlineData("/cs2/rifles/ak-47/", "/cs2/rifles/ak-47/")]
    [InlineData("/cs2/rifles/ak-47/?sort=price&direction=ascending", "/cs2/rifles/ak-47/")]
    [InlineData("/cs2/rifles/ak-47/?price-from=1&columns=all", "/cs2/rifles/ak-47/")]
    public async Task A_list_is_a_public_page_with_one_link_per_item(string path, string canonicalPath)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, canonicalPath, Robots, "public");
        var document = new HtmlParser().ParseDocument(html);
        var isTable = path.Contains("columns=all", StringComparison.Ordinal);
        Assert.Equal(isTable, document.QuerySelector("table.data-table caption") is not null);
        var rows = document.QuerySelectorAll(isTable ? "table.data-table tbody tr" : ".item-grid > li");
        Assert.NotEmpty(rows);
        Assert.All(rows, row => Assert.Single(row.QuerySelectorAll("a")));
        Assert.NotNull(document.QuerySelector("a[href='/cs2/items/ak-47-redline/']"));
        Assert.Empty(document.QuerySelectorAll(".data-table__scroll .advertising-slot"));
        Assert.Contains("\"ItemList\"", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/cs2/rifles/?page=99")]
    [InlineData("/cs2/rifles/no-such-weapon/")]
    [InlineData("/cs2/no-such-category/")]
    [InlineData("/cs2/rifles/ak-47/?price-from=1000000")]
    public async Task An_unknown_list_a_page_beyond_the_last_or_a_filter_without_a_match_is_a_404(string path)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task The_cases_path_is_not_answered_by_the_category_list()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/cs2/cases/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain("item-list-items-heading", html, StringComparison.Ordinal);
    }
}
