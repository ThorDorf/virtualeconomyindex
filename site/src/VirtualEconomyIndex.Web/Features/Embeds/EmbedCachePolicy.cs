using Microsoft.AspNetCore.OutputCaching;
using VirtualEconomyIndex.Web.Seo.Caching.Policies;

namespace VirtualEconomyIndex.Web.Features.Embeds;

/// <summary>The cache policy of the page behind a frame, kept once per known parameter: other sites add their own to the address.</summary>
internal sealed class EmbedCachePolicy(CachePolicyOptions options) : IOutputCachePolicy
{
    private readonly TaggedOutputCachePolicy pagePolicy = new(options);

    public async ValueTask CacheRequestAsync(OutputCacheContext context, CancellationToken cancellation)
    {
        await pagePolicy.CacheRequestAsync(context, cancellation);
        context.CacheVaryByRules.QueryKeys = new([EmbedParameters.ThemeParameter, EmbedParameters.RangeParameter, EmbedParameters.VariantParameter]);
    }

    public ValueTask ServeFromCacheAsync(OutputCacheContext context, CancellationToken cancellation) => pagePolicy.ServeFromCacheAsync(context, cancellation);

    public ValueTask ServeResponseAsync(OutputCacheContext context, CancellationToken cancellation) => pagePolicy.ServeResponseAsync(context, cancellation);
}
