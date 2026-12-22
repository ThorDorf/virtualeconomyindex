using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Search.Results;

/// <summary>The search page against the sample database (task WEB-043, convention W12 b).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class SearchIntegrationTests(DatabaseFixture fixture)
{
    [Theory]
    [InlineData("/search/?q=redline", "AK-47 | Redline")]
    [InlineData("/search/?q=zzzzqqq", "No results for")]
    [InlineData("/search/", "Type at least two characters")]
    public async Task The_page_is_never_cached_and_never_indexed(string path, string expected)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, "/search/", "noindex, nofollow", "private, no-store");
        Assert.Contains(expected, new HtmlParser().ParseDocument(html).Body!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Markup_in_the_query_is_encoded_in_the_body_and_the_title()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync(new Uri("/search/?q=%3Cb%3Ex%3C%2Fb%3E", UriKind.Relative));

        Assert.DoesNotContain("<b>x</b>", html, StringComparison.Ordinal);
        Assert.Equal("Search: <b>x</b>", new HtmlParser().ParseDocument(html).Title);
    }
}
