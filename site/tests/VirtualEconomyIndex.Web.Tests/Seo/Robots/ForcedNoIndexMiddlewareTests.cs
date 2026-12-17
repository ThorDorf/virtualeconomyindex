using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Robots;

namespace VirtualEconomyIndex.Web.Tests.Seo.Robots;

public sealed class ForcedNoIndexMiddlewareTests
{
    [Fact]
    public async Task With_the_switch_on_every_response_carries_the_robots_header_even_when_it_is_not_found()
    {
        var middleware = CreateMiddleware(forceNoIndex: true, responseStatusCode: StatusCodes.Status404NotFound);
        var (context, feature) = CreateContext();

        await middleware.InvokeAsync(context);
        await feature.FireOnStartingAsync();

        Assert.Equal(404, context.Response.StatusCode);
        Assert.Equal(ForcedNoIndexMiddleware.HeaderValue, context.Response.Headers[ForcedNoIndexMiddleware.HeaderName].ToString());
    }

    [Fact]
    public async Task With_the_switch_off_the_middleware_adds_no_header()
    {
        var middleware = CreateMiddleware(forceNoIndex: false, responseStatusCode: StatusCodes.Status200OK);
        var (context, feature) = CreateContext();

        await middleware.InvokeAsync(context);
        await feature.FireOnStartingAsync();

        Assert.False(context.Response.Headers.ContainsKey(ForcedNoIndexMiddleware.HeaderName));
    }

    [Fact]
    public async Task The_header_overwrites_a_value_the_page_set()
    {
        var middleware = new ForcedNoIndexMiddleware(
            context =>
            {
                context.Response.Headers[ForcedNoIndexMiddleware.HeaderName] = "index, follow";
                return Task.CompletedTask;
            },
            Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com", ForceNoIndex = true }));
        var (context, feature) = CreateContext();

        await middleware.InvokeAsync(context);
        await feature.FireOnStartingAsync();

        Assert.Equal(ForcedNoIndexMiddleware.HeaderValue, context.Response.Headers[ForcedNoIndexMiddleware.HeaderName].ToString());
    }

    private static (HttpContext Context, StartingResponseFeature Feature) CreateContext()
    {
        var feature = new StartingResponseFeature();
        var context = new DefaultHttpContext();
        context.Features.Set<IHttpResponseFeature>(feature);
        return (context, feature);
    }

    private static ForcedNoIndexMiddleware CreateMiddleware(bool forceNoIndex, int responseStatusCode)
    {
        return new ForcedNoIndexMiddleware(
            context =>
            {
                context.Response.StatusCode = responseStatusCode;
                return Task.CompletedTask;
            },
            Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com", ForceNoIndex = forceNoIndex }));
    }

    /// <summary>Records <c>OnStarting</c> callbacks and runs them the way the server does before the first byte.</summary>
    private sealed class StartingResponseFeature : HttpResponseFeature
    {
        private readonly List<(Func<object, Task> Callback, object State)> callbacks = [];

        public override void OnStarting(Func<object, Task> callback, object state)
        {
            callbacks.Add((callback, state));
        }

        public async Task FireOnStartingAsync()
        {
            for (var index = callbacks.Count - 1; index >= 0; index--)
            {
                await callbacks[index].Callback(callbacks[index].State);
            }
        }
    }
}
