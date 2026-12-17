using Microsoft.AspNetCore.OutputCaching;

namespace VirtualEconomyIndex.Web.Seo.Caching.Policies;

/// <summary>
/// The one output cache policy of every public page: caches <c>GET</c> and <c>HEAD</c> for the configured duration,
/// varies by the full query string, and never stores a response with status 500 or above or one that sets a cookie.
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
        if (response.StatusCode >= StatusCodes.Status500InternalServerError || response.Headers.ContainsKey("Set-Cookie"))
        {
            context.AllowCacheStorage = false;
        }

        return ValueTask.CompletedTask;
    }
}
