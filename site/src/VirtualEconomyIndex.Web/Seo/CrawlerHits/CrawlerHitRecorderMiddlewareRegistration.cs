using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>
/// Places <see cref="CrawlerHitRecorderMiddleware"/> at order 55 of the SEO pipeline (rule S3): inside the crawler
/// request log (50) and outside the forced <c>X-Robots-Tag</c>, redirect, canonical path and entity-tag middleware, so
/// 301, 304, 404 and 410 answers are recorded, and before the output cache, so cache hits are recorded too.
/// </summary>
public sealed class CrawlerHitRecorderMiddlewareRegistration : ISeoMiddlewareRegistration
{
    public const int PipelineOrder = 55;

    public int Order => PipelineOrder;

    public void Configure(IApplicationBuilder application)
    {
        ArgumentNullException.ThrowIfNull(application);

        application.UseMiddleware<CrawlerHitRecorderMiddleware>();
    }
}
