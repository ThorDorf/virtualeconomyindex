using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Web.Seo.Normalisation;
using VirtualEconomyIndex.Web.Seo.Redirects;

namespace VirtualEconomyIndex.Web.Tests.Seo.Redirects;

public sealed class RedirectMiddlewareTests
{
    [Theory]
    [InlineData("GET")]
    [InlineData("HEAD")]
    public async Task A_moved_path_gets_one_301_to_the_final_path(string method)
    {
        var (context, nextWasCalled) = await InvokeAsync(method, "/cs2/items/old/", string.Empty);

        Assert.False(nextWasCalled());
        Assert.Equal(301, context.Response.StatusCode);
        Assert.Equal("/cs2/items/new/", context.Response.Headers.Location.Single());
        Assert.Equal("public, max-age=3600", context.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task The_old_path_is_normalised_before_the_lookup()
    {
        var (context, nextWasCalled) = await InvokeAsync("GET", "/CS2/Items/Old", string.Empty);

        Assert.False(nextWasCalled());
        Assert.Equal(301, context.Response.StatusCode);
        Assert.Equal("/cs2/items/new/", context.Response.Headers.Location.Single());
    }

    [Fact]
    public async Task A_gone_path_gets_410_with_an_empty_body()
    {
        var (context, nextWasCalled) = await InvokeAsync("GET", "/cs2/items/removed/", string.Empty);

        Assert.False(nextWasCalled());
        Assert.Equal(410, context.Response.StatusCode);
        Assert.False(context.Response.Headers.ContainsKey("Location"));
        Assert.Equal("public, max-age=3600", context.Response.Headers.CacheControl.ToString());
        Assert.Equal(0, context.Response.Body.Length);
    }

    [Fact]
    public async Task A_path_without_an_entry_passes_through()
    {
        var (context, nextWasCalled) = await InvokeAsync("GET", "/cs2/items/other/", string.Empty);

        Assert.True(nextWasCalled());
        Assert.Equal(200, context.Response.StatusCode);
        Assert.False(context.Response.Headers.ContainsKey("Location"));
    }

    [Fact]
    public async Task A_post_passes_through()
    {
        var (context, nextWasCalled) = await InvokeAsync("POST", "/cs2/items/old/", string.Empty);

        Assert.True(nextWasCalled());
        Assert.Equal(200, context.Response.StatusCode);
    }

    [Fact]
    public async Task The_query_string_is_kept_without_page_one()
    {
        var (context, _) = await InvokeAsync("GET", "/cs2/items/old/", "?page=1&sort=price&window=7d");

        Assert.Equal("/cs2/items/new/?sort=price&window=7d", context.Response.Headers.Location.Single());
    }

    [Fact]
    public async Task A_later_page_number_is_kept()
    {
        var (context, _) = await InvokeAsync("GET", "/cs2/items/old/", "?page=2");

        Assert.Equal("/cs2/items/new/?page=2", context.Response.Headers.Location.Single());
    }

    private static async Task<(HttpContext Context, Func<bool> NextWasCalled)> InvokeAsync(string method, string path, string query)
    {
        var redirects = new FakeRedirectsQuery();
        redirects.AddMoved("/cs2/items/old/", "/cs2/items/new/");
        redirects.AddGone("/cs2/items/removed/");
        var table = RedirectTableFactory.Create(redirects, new FakeTimeProvider());

        var called = false;
        var middleware = new RedirectMiddleware(
            _ =>
            {
                called = true;
                return Task.CompletedTask;
            },
            new CanonicalPathResolver(),
            table);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        context.Request.Method = method;
        context.Request.Path = path;
        context.Request.QueryString = new QueryString(query);

        await middleware.InvokeAsync(context);
        return (context, () => called);
    }
}
