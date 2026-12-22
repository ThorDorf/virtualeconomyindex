using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Tests.Seo.Caching.Policies;

/// <summary>Counts how often the handlers of the cached test endpoints run (the "fake query" of the integration test).</summary>
public sealed class CachedPageCallCounter
{
    public static CachedPageCallCounter Instance { get; } = new();

    private int count;

    public int Count => Volatile.Read(ref count);

    public int Increment() => Interlocked.Increment(ref count);
}

/// <summary>
/// Test-only endpoints, found by module discovery: a page cached with the <c>ItemPage</c> policy and tagged
/// <c>item:test</c>, a page that sets a cookie, and one that fails.
/// </summary>
public sealed class CachedPageEndpointModule : IEndpointModule
{
    public const string CachedPath = "/testing/cached-page/";
    public const string CookiePath = "/testing/cached-cookie-page/";
    public const string ErrorPath = "/testing/cached-error-page/";
    public const string MissingPath = "/testing/cached-missing-page/";
    public const string Tag = "item:test";

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(CachedPath, (HttpContext context) =>
        {
            context.Features.Get<IOutputCacheFeature>()?.Context.Tags.Add(Tag);
            return CachedPageCallCounter.Instance.Increment().ToString(CultureInfo.InvariantCulture);
        }).CacheOutput(OutputCachePolicyNames.ItemPage);

        endpoints.MapGet(CookiePath, (HttpContext context) =>
        {
            context.Response.Cookies.Append("test", "1");
            return CachedPageCallCounter.Instance.Increment().ToString(CultureInfo.InvariantCulture);
        }).CacheOutput(OutputCachePolicyNames.ItemPage);

        endpoints.MapGet(ErrorPath, (HttpContext context) =>
        {
            CachedPageCallCounter.Instance.Increment();
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return "unavailable";
        }).CacheOutput(OutputCachePolicyNames.ItemPage);

        endpoints.MapGet(MissingPath, () => Results.NotFound()).CacheOutput(OutputCachePolicyNames.ItemPage);
    }
}
