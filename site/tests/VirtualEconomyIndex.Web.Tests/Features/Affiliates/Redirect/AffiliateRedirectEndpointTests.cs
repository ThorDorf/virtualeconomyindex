using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Web.Features.Affiliates.Destinations;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.Redirect;

/// <summary>The endpoint in the one Web host, with the variant resolver, destination builder and writer replaced by test doubles.</summary>
public sealed class AffiliateRedirectEndpointTests
{
    private const string Chrome = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    private static readonly DateTimeOffset Now = new(2027, 3, 10, 12, 30, 0, TimeSpan.Zero);

    [Fact]
    public async Task Redirects_with_the_headers_of_rule_3_and_logs_one_click()
    {
        var writer = new RecordingClickWriter();
        using var host = CreateHost(writer);
        using var client = CreateClient(host, Chrome);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/go/sample/?item=sample-item&variant=sample-variant&placement=ComparisonTable");
        request.Headers.Referrer = new Uri("http://localhost/cs2/items/sample-item/sample-variant/");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(new Uri("https://sample.example.test/listing/7001"), response.Headers.Location);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        Assert.Equal("noindex, nofollow", string.Join(", ", response.Headers.GetValues("X-Robots-Tag")));
        Assert.False(response.Headers.Contains("Set-Cookie"));

        var click = Assert.Single(writer.Clicks);
        Assert.Equal(Now.UtcDateTime, click.ClickedAtUtc);
        Assert.Equal(DateTimeKind.Utc, click.ClickedAtUtc.Kind);
        Assert.Equal(FixedDestinationBuilder.MarketplaceIdentifier, click.MarketplaceIdentifier);
        Assert.Equal(FixedVariantResolver.VariantIdentifier, click.VariantIdentifier);
        Assert.Equal("Variant", click.PageType);
        Assert.Equal("ComparisonTable", click.Placement);
        Assert.True(click.IsAffiliateLink);
        Assert.Null(click.CountryCode);
        Assert.Equal(DeviceClass.Desktop, click.DeviceClass);
        Assert.Matches("^[0-9a-f]{64}$", click.AddressHash);
    }

    [Fact]
    public async Task Unknown_placement_and_foreign_referer_are_stored_as_unknown()
    {
        var writer = new RecordingClickWriter();
        using var host = CreateHost(writer);
        using var client = CreateClient(host, Chrome);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/go/sample/?placement=Sidebar");
        request.Headers.Referrer = new Uri("https://other.example.test/cs2/items/sample-item/");
        request.Headers.Add("Sec-CH-UA-Mobile", "?1");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(new Uri("https://sample.example.test/listing/home"), response.Headers.Location);
        var click = Assert.Single(writer.Clicks);
        Assert.Equal("Unknown", click.Placement);
        Assert.Equal("Unknown", click.PageType);
        Assert.Null(click.VariantIdentifier);
        Assert.Equal(DeviceClass.Mobile, click.DeviceClass);
    }

    [Theory]
    [InlineData("/go/sample/?url=https%3A%2F%2Fevil.example.test%2F")]
    [InlineData("/go/sample/?destination=https%3A%2F%2Fevil.example.test%2F")]
    [InlineData("/go/sample/?url=https%3A%2F%2Fevil.example.test%2F&destination=%2F%2Fevil.example.test&returnUrl=https%3A%2F%2Fevil.example.test")]
    public async Task A_url_or_destination_parameter_never_changes_the_target(string path)
    {
        using var host = CreateHost(new RecordingClickWriter());
        using var client = CreateClient(host, Chrome);

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(new Uri("https://sample.example.test/listing/home"), response.Headers.Location);
    }

    [Theory]
    [InlineData("/go/unknown/")]
    [InlineData("/go/sample/?item=unknown-item")]
    [InlineData("/go/sample/?item=sample-item&variant=unknown-variant")]
    [InlineData("/go/sample/?variant=sample-variant")]
    public async Task Unknown_marketplace_item_or_variant_returns_404_and_logs_nothing(string path)
    {
        var writer = new RecordingClickWriter();
        using var host = CreateHost(writer);
        using var client = CreateClient(host, Chrome);

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.Empty(writer.Clicks);
    }

    [Theory]
    [InlineData("Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)")]
    [InlineData("Slack Link Preview")]
    public async Task Crawlers_are_redirected_but_not_logged(string userAgent)
    {
        var writer = new RecordingClickWriter();
        using var host = CreateHost(writer);
        using var client = CreateClient(host, userAgent);

        using var response = await client.GetAsync(new Uri("/go/sample/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Empty(writer.Clicks);
    }

    [Fact]
    public async Task The_redirect_still_works_when_the_insert_throws()
    {
        var writer = new ThrowingClickWriter();
        using var host = CreateHost(writer);
        using var client = CreateClient(host, Chrome);

        using var response = await client.GetAsync(new Uri("/go/sample/?item=sample-item&variant=sample-variant", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(new Uri("https://sample.example.test/listing/7001"), response.Headers.Location);
        Assert.Equal(1, writer.Attempts);
    }

    [Fact]
    public async Task A_cookie_sent_with_the_request_is_neither_read_nor_answered()
    {
        var writer = new RecordingClickWriter();
        using var host = CreateHost(writer);
        using var client = CreateClient(host, Chrome);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/go/sample/");
        request.Headers.Add("Cookie", "advertising-free=1; session=sample");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.Single(writer.Clicks);
    }

    private static WebApplicationFactory<Program> CreateHost(IAffiliateClickWriter writer)
    {
        return new HostingWebApplicationFactory().WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
            services.AddScoped<IAffiliateRedirectVariantResolver, FixedVariantResolver>();
            services.AddScoped<IAffiliateDestinationBuilder, FixedDestinationBuilder>();
            services.AddSingleton(writer);
        }));
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> host, string userAgent)
    {
        var client = host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
        client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
        return client;
    }
}
