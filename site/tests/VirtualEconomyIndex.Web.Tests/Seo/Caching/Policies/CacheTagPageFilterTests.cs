using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Caching.Policies;

namespace VirtualEconomyIndex.Web.Tests.Seo.Caching.Policies;

public sealed class CacheTagPageFilterTests
{
    private sealed class TestPage : PublicPageModel;

    /// <summary>
    /// Runs the filter inside a real output cache pipeline, so that <see cref="IOutputCacheFeature"/> holds a real
    /// context, and returns the tags of that context afterwards (null when the request has no feature).
    /// </summary>
    private static async Task<IReadOnlyCollection<string>?> RunAsync(object handler, params string[] tags)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddOutputCache();
        await using var application = builder.Build();
        application.UseOutputCache();

        IReadOnlyCollection<string>? collected = null;
        application.MapGet("/", async (HttpContext httpContext) =>
        {
            if (handler is TestPage page)
            {
                foreach (var tag in tags)
                {
                    page.Metadata.CacheTags.Add(tag);
                }
            }

            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
            var executing = new ResultExecutingContext(actionContext, [], new EmptyResult(), handler);
            await new CacheTagPageFilter().OnResultExecutionAsync(
                executing,
                () => Task.FromResult(new ResultExecutedContext(actionContext, [], executing.Result, handler)));
            collected = httpContext.Features.Get<IOutputCacheFeature>()?.Context.Tags.ToArray();
            return Results.Ok();
        }).CacheOutput();

        await application.StartAsync();
        using var client = application.GetTestClient();
        using var response = await client.GetAsync("/");
        response.EnsureSuccessStatusCode();
        return collected;
    }

    [Fact]
    public async Task Every_cache_tag_of_the_page_is_copied()
    {
        var tags = await RunAsync(new TestPage(), "item:12", "prices:cs2");

        Assert.NotNull(tags);
        Assert.Equal(["item:12", "prices:cs2"], tags.Order(StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public async Task A_handler_that_is_not_a_public_page_model_adds_nothing()
    {
        var tags = await RunAsync(new object());

        Assert.NotNull(tags);
        Assert.Empty(tags);
    }

    [Fact]
    public async Task A_request_without_the_output_cache_feature_does_not_fail()
    {
        var httpContext = new DefaultHttpContext();
        var page = new TestPage();
        page.Metadata.CacheTags.Add("home");
        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        var executing = new ResultExecutingContext(actionContext, [], new EmptyResult(), page);
        var executed = false;

        await new CacheTagPageFilter().OnResultExecutionAsync(executing, () =>
        {
            executed = true;
            return Task.FromResult(new ResultExecutedContext(actionContext, [], executing.Result, page));
        });

        Assert.True(executed);
    }
}
