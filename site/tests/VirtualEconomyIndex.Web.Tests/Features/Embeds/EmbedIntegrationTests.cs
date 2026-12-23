using System.Net;
using System.Security.Cryptography;
using System.Text;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.Embeds;

/// <summary>The charts other sites show in a frame, and the section of our pages that offers them, against the sample database.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class EmbedIntegrationTests(DatabaseFixture fixture)
{
    [Theory]
    [InlineData("/cs2/items/ak-47-redline/")]
    [InlineData("/cs2/items/ak-47-redline/?variant=stattrak-field-tested")]
    [InlineData("/cs2/cases/kilowatt-case/")]
    [InlineData("/indexes/cs2-100/")]
    public async Task The_snippet_of_a_page_leads_to_a_frame_with_the_same_price_that_links_back(string path)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var page = Parse(await client.GetStringAsync(new Uri(path, UriKind.Relative)));

        var snippet = Parse(page.QuerySelector("#embed-snippet")!.TextContent);
        var link = Assert.Single(snippet.QuerySelectorAll("a"));
        Assert.Equal("Virtual Economy Index", link.TextContent);
        Assert.EndsWith(path.Split('?')[0], link.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Null(link.GetAttribute("rel"));

        var frameAddress = new Uri(snippet.QuerySelector("iframe")!.GetAttribute("src")!);
        var frameBody = await client.GetStringAsync(new Uri(frameAddress.PathAndQuery, UriKind.Relative));
        var frame = Parse(frameBody);
        Assert.Contains(frame.QuerySelector(".value")!.FirstChild!.TextContent.Trim(), page.QuerySelector("main")!.TextContent, StringComparison.Ordinal);
        Assert.Equal(link.GetAttribute("href"), Assert.Single(frame.QuerySelectorAll("a")).GetAttribute("href"));
        Assert.Single(frame.QuerySelectorAll("svg"));
        Assert.Empty(frame.QuerySelectorAll("script, img, link"));
    }

    [Fact]
    public async Task Any_site_may_frame_the_chart_and_no_other_page_also_when_it_comes_from_the_cache()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        for (var request = 0; request < 2; request++)
        {
            using var response = await client.GetAsync(new Uri("/embed/v1/indexes/cs2-100/chart/", UriKind.Relative));
            var style = Parse(await response.Content.ReadAsStringAsync()).QuerySelector("style")!.TextContent;
            var policy = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Contains("frame-ancestors *", policy, StringComparison.Ordinal);
            Assert.Contains("'sha256-" + Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(style))) + "'", policy, StringComparison.Ordinal);
            Assert.Equal("noindex", response.Headers.GetValues("X-Robots-Tag").Single());
            Assert.Equal(TimeSpan.FromMinutes(5), response.Headers.CacheControl?.SharedMaxAge);
            Assert.False(response.Headers.Contains("Set-Cookie"));
        }

        using var ordinary = await client.GetAsync(new Uri("/indexes/cs2-100/", UriKind.Relative));
        Assert.Contains("frame-ancestors 'none'", ordinary.Headers.GetValues("Content-Security-Policy").Single(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("?theme=blue&range=5-years&variant=none", "dark", 90)]
    [InlineData("?theme=light&range=30-days", "light", 30)]
    public async Task An_unknown_parameter_falls_back_and_never_shows_more_than_ninety_days(string query, string theme, int days)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        var frame = Parse(await client.GetStringAsync(new Uri("/embed/v1/items/cs2/ak-47-redline/chart/" + query, UriKind.Relative)));

        Assert.Equal(theme, frame.DocumentElement.ClassName);
        Assert.InRange(frame.QuerySelector(".line")!.GetAttribute("points")!.Split(' ').Length, days - 1, days + 1);
    }

    [Theory]
    [InlineData("/embed/v1/items/cs2/not-an-item/chart/")]
    [InlineData("/embed/v1/indexes/not-an-index/chart/")]
    public async Task A_chart_that_does_not_exist_says_so_inside_the_frame(string path)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("This chart is not available.", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Contains("frame-ancestors *", response.Headers.GetValues("Content-Security-Policy").Single(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task While_the_frames_are_off_no_page_offers_them()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var off = factory.WithWebHostBuilder(builder => builder.UseSetting("Embeds:Enabled", "false"));
        using var client = off.CreateClient();

        Assert.Null(Parse(await client.GetStringAsync(new Uri("/cs2/items/ak-47-redline/", UriKind.Relative))).QuerySelector("#embed-snippet"));
        using var response = await client.GetAsync(new Uri("/embed/v1/items/cs2/ak-47-redline/chart/", UriKind.Relative));
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static IHtmlDocument Parse(string html) => new HtmlParser().ParseDocument(html);
}
