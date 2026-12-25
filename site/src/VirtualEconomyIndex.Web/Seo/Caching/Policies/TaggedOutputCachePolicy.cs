using Microsoft.AspNetCore.OutputCaching;
using VirtualEconomyIndex.Web.Features.PageCompression;

namespace VirtualEconomyIndex.Web.Seo.Caching.Policies;

/// <summary>
/// The one output cache policy of every public page: caches <c>GET</c> and <c>HEAD</c> for the configured duration,
/// varies by the full query string, and never stores an error response or one that sets a cookie. The page of an
/// error is written after this cache has run, so a stored 404 would be served without its page, and would outlive the
/// publication of the address.
/// Tags are added by <see cref="CacheTagPageFilter"/>.
/// </summary>
public sealed class TaggedOutputCachePolicy : IOutputCachePolicy
{
    private readonly CachePolicyOptions options;

    public TaggedOutputCachePolicy(CachePolicyOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        this.options = options;
    }

    public ValueTask CacheRequestAsync(OutputCacheContext context, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = context.HttpContext.Request;
        var isReadMethod = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method);
        var isEnabled = isReadMethod && options.DurationSeconds > 0;

        context.EnableOutputCaching = isEnabled;
        context.AllowCacheLookup = isEnabled;
        context.AllowCacheStorage = isEnabled;
        context.AllowLocking = isEnabled;
        if (!isEnabled)
        {
            return ValueTask.CompletedTask;
        }

        context.ResponseExpirationTimeSpan = TimeSpan.FromSeconds(options.DurationSeconds);
        context.CacheVaryByRules.QueryKeys = "*";
        if (PageEncoding.Settle(request) is { } encoding)
        {
            context.CacheVaryByRules.VaryByValues["encoding"] = encoding;
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask ServeFromCacheAsync(OutputCacheContext context, CancellationToken cancellation)
    {
        return ValueTask.CompletedTask;
    }

    public ValueTask ServeResponseAsync(OutputCacheContext context, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(context);

        var response = context.HttpContext.Response;
        if (response.StatusCode >= StatusCodes.Status400BadRequest || response.Headers.ContainsKey("Set-Cookie"))
        {
            context.AllowCacheStorage = false;
        }

        return ValueTask.CompletedTask;
    }
}
