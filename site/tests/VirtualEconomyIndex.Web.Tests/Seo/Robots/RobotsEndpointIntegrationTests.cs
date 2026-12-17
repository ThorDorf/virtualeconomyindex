using System.Net;
using VirtualEconomyIndex.Web.Seo.Robots;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Seo.Robots;

/// <summary>The one Web host serves <c>/robots.txt</c> with the shipped configuration and the <c>Seo:ForceNoIndex</c> switch.</summary>
[Trait("Category", "Integration")]
public sealed class RobotsEndpointIntegrationTests
{
    private const string UnknownPath = "/testing/no-such-page/";

    [Fact]
    public async Task Robots_txt_is_plain_text_with_the_sitemap_line_and_the_sitemap_cache_header()
    {
        using var factory = new HostingWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(RobotsEndpointModule.Path);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
        Assert.EndsWith("\nSitemap: https://virtualeconomyindex.com/sitemap.xml\n", body, StringComparison.Ordinal);
        Assert.Contains("Disallow: /owner/", body, StringComparison.Ordinal);
        Assert.Contains("Allow: /api/docs/", body, StringComparison.Ordinal);
        Assert.Equal("public, max-age=3600", response.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task With_the_force_no_index_switch_robots_txt_disallows_everything_and_every_response_is_noindex()
    {
        using var factory = new HostingWebApplicationFactory(additionalSettings: new Dictionary<string, string?>
        {
            ["Seo:ForceNoIndex"] = "true",
        });
        using var client = factory.CreateClient();

        using var robotsResponse = await client.GetAsync(RobotsEndpointModule.Path);
        using var notFoundResponse = await client.GetAsync(UnknownPath);

        Assert.Equal("User-agent: *\nDisallow: /\n", await robotsResponse.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.NotFound, notFoundResponse.StatusCode);
        Assert.Equal("noindex, nofollow", notFoundResponse.Headers.GetValues("X-Robots-Tag").Single());
        Assert.Equal("noindex, nofollow", robotsResponse.Headers.GetValues("X-Robots-Tag").Single());
    }
}
