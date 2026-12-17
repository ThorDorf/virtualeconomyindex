using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Seo.Caching.Headers;

/// <summary>The cache headers in the one Web host, on the test-only page of <see cref="CacheHeadersTestEndpointModule"/>.</summary>
[Trait("Category", "Integration")]
public sealed partial class CacheHeadersIntegrationTests
{
    [GeneratedRegex("<time datetime=\"(?<value>[^\"]+)\">")]
    private static partial Regex VisibleTimePattern();

    private static HttpClient CreateClient(HostingWebApplicationFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });

    [Fact]
    public async Task A_second_request_with_the_entity_tag_of_the_first_returns_304()
    {
        using var factory = new HostingWebApplicationFactory();
        using var client = CreateClient(factory);

        using var first = await client.GetAsync(CacheHeadersTestEndpointModule.PagePath);
        var tag = first.Headers.ETag;
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.NotNull(tag);

        using var request = new HttpRequestMessage(HttpMethod.Get, CacheHeadersTestEndpointModule.PagePath);
        request.Headers.IfNoneMatch.Add(tag);
        using var second = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotModified, second.StatusCode);
        Assert.Empty(await second.Content.ReadAsByteArrayAsync());
        Assert.Equal(tag, second.Headers.ETag);
        Assert.Equal("public, max-age=60, s-maxage=300, stale-while-revalidate=86400", second.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task A_request_with_if_modified_since_equal_to_last_modified_returns_304()
    {
        using var factory = new HostingWebApplicationFactory();
        using var client = CreateClient(factory);

        using var first = await client.GetAsync(CacheHeadersTestEndpointModule.PagePath);
        using var request = new HttpRequestMessage(HttpMethod.Get, CacheHeadersTestEndpointModule.PagePath);
        request.Headers.IfModifiedSince = first.Content.Headers.LastModified;
        using var second = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotModified, second.StatusCode);
    }

    [Fact]
    public async Task The_visible_time_last_modified_and_the_content_modified_time_are_the_same_instant()
    {
        using var factory = new HostingWebApplicationFactory();
        using var client = CreateClient(factory);

        using var response = await client.GetAsync(CacheHeadersTestEndpointModule.PagePath);
        var body = await response.Content.ReadAsStringAsync();

        var expected = new DateTimeOffset(CacheHeadersTestEndpointModule.ContentModifiedAtUtc, TimeSpan.Zero);
        var match = VisibleTimePattern().Match(body);
        Assert.True(match.Success, body);
        var visible = DateTimeOffset.Parse(match.Groups["value"].Value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);
        var lastModified = response.Content.Headers.LastModified;

        Assert.Equal(expected, visible);
        Assert.Equal(expected, lastModified);
    }

    [Fact]
    public async Task The_page_is_identical_with_and_without_cookies_and_sets_none()
    {
        using var factory = new HostingWebApplicationFactory();
        using var client = CreateClient(factory);

        using var withoutCookies = await client.GetAsync(CacheHeadersTestEndpointModule.PagePath);
        using var request = new HttpRequestMessage(HttpMethod.Get, CacheHeadersTestEndpointModule.PagePath);
        request.Headers.TryAddWithoutValidation("Cookie", PublicResponsesNeverSetCookiesTests.VisitorCookies);
        using var withCookies = await client.SendAsync(request);

        Assert.False(withoutCookies.Headers.Contains("Set-Cookie"));
        Assert.False(withCookies.Headers.Contains("Set-Cookie"));
        Assert.Equal(await withoutCookies.Content.ReadAsByteArrayAsync(), await withCookies.Content.ReadAsByteArrayAsync());
        Assert.Equal(withoutCookies.Headers.ETag, withCookies.Headers.ETag);
    }
}
