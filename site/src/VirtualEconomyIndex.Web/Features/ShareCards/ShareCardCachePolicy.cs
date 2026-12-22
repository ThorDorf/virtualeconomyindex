using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Primitives;
using VirtualEconomyIndex.Web.Seo.Caching.Policies;

namespace VirtualEconomyIndex.Web.Features.ShareCards;

/// <summary>
/// The <c>ShareCard</c> policy for the picture routes. Only a drawn card is kept: a card that is missing or could not be drawn
/// is tried again at the next request. The query string is ignored, so a card is drawn once whatever stands behind its address.
/// </summary>
internal sealed class ShareCardCachePolicy(CachePolicyOptions options) : IOutputCachePolicy
{
    private readonly TaggedOutputCachePolicy pagePolicy = new(options);

    public async ValueTask CacheRequestAsync(OutputCacheContext context, CancellationToken cancellation)
    {
        await pagePolicy.CacheRequestAsync(context, cancellation);
        context.CacheVaryByRules.QueryKeys = StringValues.Empty;
    }

    public ValueTask ServeFromCacheAsync(OutputCacheContext context, CancellationToken cancellation) =>
        pagePolicy.ServeFromCacheAsync(context, cancellation);

    public async ValueTask ServeResponseAsync(OutputCacheContext context, CancellationToken cancellation)
    {
        await pagePolicy.ServeResponseAsync(context, cancellation);
        if (context.HttpContext.Response.StatusCode != StatusCodes.Status200OK)
        {
            context.AllowCacheStorage = false;
        }
    }
}
