using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>
/// Places <see cref="PageViewCounterMiddleware"/> at order 45 of the SEO pipeline, before the output cache, so that
/// answers served from the cache are counted too (architecture section 1).
/// </summary>
public sealed class PageViewCounterMiddlewareRegistration : ISeoMiddlewareRegistration
{
    public const int PipelineOrder = 45;

    public int Order => PipelineOrder;

    public void Configure(IApplicationBuilder application)
    {
        ArgumentNullException.ThrowIfNull(application);

        application.UseMiddleware<PageViewCounterMiddleware>();
    }
}
