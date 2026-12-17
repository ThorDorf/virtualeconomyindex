using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.OutputCaching;

namespace VirtualEconomyIndex.Web.Seo.Caching.Policies;

/// <summary>
/// Copies <see cref="PageMetadata.CacheTags"/> of a <see cref="PublicPageModel"/> to the output cache entry, so that
/// <c>IOutputCacheStore.EvictByTagAsync</c> reaches it (architecture section 3.4).
/// </summary>
public sealed class CacheTagPageFilter : IAsyncResultFilter
{
    public Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        if (context.Controller is PublicPageModel page)
        {
            var tags = context.HttpContext.Features.Get<IOutputCacheFeature>()?.Context.Tags;
            if (tags is not null)
            {
                foreach (var tag in page.Metadata.CacheTags)
                {
                    tags.Add(tag);
                }
            }
        }

        return next();
    }
}
