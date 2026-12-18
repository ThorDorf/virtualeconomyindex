using Microsoft.AspNetCore.Http;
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

    private static async Task<(HttpContext Context, Func<bool> NextWasCalled)> InvokeAsync(string method, string path, string query)
    {
        var called = false;
        var middleware = new CanonicalPathMiddleware(
            _ =>
            {
                called = true;
                return Task.CompletedTask;
            },
            new CanonicalPathResolver());
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Path = path;
        context.Request.QueryString = new QueryString(query);

        await middleware.InvokeAsync(context);
        return (context, () => called);
    }
}
