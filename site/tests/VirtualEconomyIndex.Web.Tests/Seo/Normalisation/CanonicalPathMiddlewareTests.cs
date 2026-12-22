using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Normalisation;

namespace VirtualEconomyIndex.Web.Tests.Seo.Normalisation;

public sealed class CanonicalPathMiddlewareTests
{
    [Fact]
    public async Task A_post_is_not_redirected()
    {
        var (context, nextWasCalled) = await InvokeAsync("POST", "/CS2/Rifles", "");

        Assert.True(nextWasCalled());
        Assert.Equal(200, context.Response.StatusCode);
        Assert.False(context.Response.Headers.ContainsKey("Location"));
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("HEAD")]
    public async Task A_changed_get_or_head_gives_one_301_with_one_location(string method)
    {
        var (context, nextWasCalled) = await InvokeAsync(method, "/CS2/Rifles", "?page=1&sort=price");

        Assert.False(nextWasCalled());
        Assert.Equal(301, context.Response.StatusCode);
        Assert.Equal("/cs2/rifles/?sort=price", context.Response.Headers.Location.Single());
        Assert.Equal("public, max-age=3600", context.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task A_canonical_get_passes_through()
    {
        var (context, nextWasCalled) = await InvokeAsync("GET", "/cs2/rifles/", "?page=2");

        Assert.True(nextWasCalled());
        Assert.Equal(200, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("http", "virtualeconomyindex.com", "/cs2/", "https://virtualeconomyindex.com/cs2/?page=2")]
    [InlineData("http", "virtualeconomyindex.com", "/CS2", "https://virtualeconomyindex.com/cs2/?page=2")]
    [InlineData("https", "virtualeconomyindex.com", "/cs2/", null)]
    [InlineData("http", "localhost", "/cs2/", null)]
    [InlineData("http", "virtualeconomyindex.com", "/jobs/run", null)]
    public async Task An_unencrypted_request_to_the_public_host_goes_to_the_encrypted_address(string scheme, string host, string path, string? location)
    {
        var (context, nextWasCalled) = await InvokeAsync("GET", path, "?page=2", scheme, host);

        Assert.Equal(location is null, nextWasCalled());
        Assert.Equal(location, context.Response.Headers.Location.SingleOrDefault());
    }

    private static async Task<(HttpContext Context, Func<bool> NextWasCalled)> InvokeAsync(string method, string path, string query, string scheme = "https", string host = "localhost")
    {
        var called = false;
        var middleware = new CanonicalPathMiddleware(
            _ =>
            {
                called = true;
                return Task.CompletedTask;
            },
            new CanonicalPathResolver(),
            Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" }));
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Scheme = scheme;
        context.Request.Host = new HostString(host);
        context.Request.Path = path;
        context.Request.QueryString = new QueryString(query);

        await middleware.InvokeAsync(context);
        return (context, () => called);
    }
}
