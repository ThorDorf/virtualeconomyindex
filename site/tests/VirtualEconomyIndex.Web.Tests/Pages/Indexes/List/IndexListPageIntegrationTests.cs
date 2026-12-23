using System.Net;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Indexes.List;

/// <summary>The page against the sample database (task WEB-039, convention W12 b).</summary>
[CollectionAttribute(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class IndexListPageIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    public async Task InitializeAsync() => await fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task The_list_is_a_public_page_that_links_the_sample_data()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/indexes/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, "/indexes/", "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        var links = document.QuerySelectorAll("table.data-table tbody th a[href^='/indexes/']");
        Assert.NotEmpty(links);
        foreach (var link in links)
        {
            using var indexPage = await client.GetAsync(new Uri(link.GetAttribute("href")!, UriKind.Relative));
            Assert.Equal(HttpStatusCode.OK, indexPage.StatusCode);
        }

        Assert.NotNull(document.QuerySelector("a[href='/methodology/index-rules/']"));

        // The change beside the number covers the same days as the line behind it.
        Assert.Contains("in 90 days", document.QuerySelector(".item-stage")!.TextContent, StringComparison.Ordinal);
    }
}
