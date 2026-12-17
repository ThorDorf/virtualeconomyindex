using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Caching.Headers;
using VirtualEconomyIndex.Web.Seo.Caching.Policies;

namespace VirtualEconomyIndex.Web.Tests.Seo.Caching.Headers;

public sealed class CacheHeaderPageFilterTests
{
    private const string ItemPageValue = "public, max-age=60, s-maxage=300, stale-while-revalidate=86400";

    private sealed class TestPage : PublicPageModel;

    private static CacheHeaderPageFilter CreateFilter()
    {
        var options = new CachingOptions();
        options.Policies[OutputCachePolicyNames.ItemPage] = new CachePolicyOptions
        {
            BrowserMaximumAgeSeconds = 60,
            SharedMaximumAgeSeconds = 300,
            StaleWhileRevalidateSeconds = 86400,
        };
        return new CacheHeaderPageFilter(new CacheControlHeaderBuilder(Options.Create(options)));
    }

    private static Endpoint EndpointWith(params object[] metadata) =>
        new(_ => Task.CompletedTask, new EndpointMetadataCollection(metadata), "test page");

    /// <summary>Runs the filter for <paramref name="handler"/> and <paramref name="result"/>; returns the response headers.</summary>
    private static async Task<IHeaderDictionary> RunAsync(
        object handler,
        IActionResult result,
        Endpoint? endpoint = null,
        ActionDescriptor? actionDescriptor = null,
        Action<HttpContext>? prepare = null)
    {
        var httpContext = new DefaultHttpContext();
        if (endpoint is not null)
        {
            httpContext.SetEndpoint(endpoint);
        }

        prepare?.Invoke(httpContext);
        var actionContext = new ActionContext(httpContext, new RouteData(), actionDescriptor ?? new ActionDescriptor());
        var executing = new ResultExecutingContext(actionContext, [], result, handler);
        var nextCalled = false;
        await CreateFilter().OnResultExecutionAsync(executing, () =>
        {
            nextCalled = true;
            return Task.FromResult(new ResultExecutedContext(actionContext, [], executing.Result, handler));
        });

        Assert.True(nextCalled);
        return httpContext.Response.Headers;
    }

    private static OutputCacheAttribute ItemPagePolicy() => new() { PolicyName = OutputCachePolicyNames.ItemPage };

    [Fact]
    public async Task A_page_result_with_a_policy_gets_the_policy_value_and_last_modified()
    {
        var page = new TestPage();
        page.Metadata.ContentModifiedAtUtc = new DateTime(2026, 12, 16, 4, 5, 6, DateTimeKind.Utc);

        var headers = await RunAsync(page, new PageResult(), EndpointWith(ItemPagePolicy()));

        Assert.Equal(ItemPageValue, headers.CacheControl.ToString());
        Assert.Equal("Wed, 16 Dec 2026 04:05:06 GMT", headers.LastModified.ToString());
    }

    [Fact]
    public async Task Last_modified_is_omitted_when_the_content_modified_time_is_null()
    {
        var headers = await RunAsync(new TestPage(), new PageResult(), EndpointWith(ItemPagePolicy()));

        Assert.Equal(ItemPageValue, headers.CacheControl.ToString());
        Assert.False(headers.ContainsKey("Last-Modified"));
    }

    [Fact]
    public async Task An_unspecified_kind_is_read_as_universal_time()
    {
        var page = new TestPage();
        page.Metadata.ContentModifiedAtUtc = new DateTime(2026, 12, 16, 4, 5, 6, DateTimeKind.Unspecified);

        var headers = await RunAsync(page, new PageResult(), EndpointWith(ItemPagePolicy()));

        Assert.Equal("Wed, 16 Dec 2026 04:05:06 GMT", headers.LastModified.ToString());
    }

    [Fact]
    public async Task A_cache_control_the_page_already_set_is_kept()
    {
        var headers = await RunAsync(
            new TestPage(),
            new PageResult(),
            EndpointWith(ItemPagePolicy()),
            prepare: httpContext => httpContext.Response.Headers.CacheControl = "public, max-age=1");

        Assert.Equal("public, max-age=1", headers.CacheControl.ToString());
    }

    [Fact]
    public async Task A_page_without_an_output_cache_attribute_is_private_and_not_stored()
    {
        var headers = await RunAsync(new TestPage(), new PageResult(), EndpointWith());

        Assert.Equal("private, no-store", headers.CacheControl.ToString());
    }

    [Fact]
    public async Task A_page_without_an_endpoint_or_attribute_is_private_and_not_stored()
    {
        var headers = await RunAsync(new TestPage(), new PageResult());

        Assert.Equal("private, no-store", headers.CacheControl.ToString());
    }

    [Fact]
    public async Task The_attribute_is_also_found_in_the_action_descriptor()
    {
        var descriptor = new ActionDescriptor { EndpointMetadata = [ItemPagePolicy()] };

        var headers = await RunAsync(new TestPage(), new PageResult(), actionDescriptor: descriptor);

        Assert.Equal(ItemPageValue, headers.CacheControl.ToString());
    }

    [Fact]
    public async Task A_not_found_result_gets_the_not_found_value()
    {
        var page = new TestPage();
        page.Metadata.ContentModifiedAtUtc = new DateTime(2026, 12, 16, 4, 5, 6, DateTimeKind.Utc);

        var headers = await RunAsync(page, new NotFoundResult(), EndpointWith(ItemPagePolicy()));

        Assert.Equal("public, s-maxage=60", headers.CacheControl.ToString());
        Assert.False(headers.ContainsKey("Last-Modified"));
    }

    [Fact]
    public async Task A_not_found_result_of_a_page_without_a_policy_gets_the_not_found_value()
    {
        var headers = await RunAsync(new TestPage(), new NotFoundResult(), EndpointWith());

        Assert.Equal("public, s-maxage=60", headers.CacheControl.ToString());
    }

    [Fact]
    public async Task A_redirect_of_a_page_with_a_policy_is_not_changed()
    {
        var headers = await RunAsync(new TestPage(), new RedirectResult("/cs2/"), EndpointWith(ItemPagePolicy()));

        Assert.False(headers.ContainsKey("Cache-Control"));
        Assert.False(headers.ContainsKey("Last-Modified"));
    }

    [Fact]
    public async Task A_handler_that_is_not_a_public_page_model_is_not_touched()
    {
        var headers = await RunAsync(new object(), new PageResult(), EndpointWith(ItemPagePolicy()));

        Assert.False(headers.ContainsKey("Cache-Control"));
    }
}
