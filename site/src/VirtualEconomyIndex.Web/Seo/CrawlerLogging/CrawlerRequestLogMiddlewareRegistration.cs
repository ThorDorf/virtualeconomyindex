using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Seo.CrawlerLogging;

/// <summary>
/// Places <see cref="CrawlerRequestLogMiddleware"/> at order 50 of the SEO pipeline (rule S3), outside the redirect and
/// entity-tag middleware, so that 301, 304, 404 and 410 answers are counted.
/// </summary>
public sealed class CrawlerRequestLogMiddlewareRegistration : ISeoMiddlewareRegistration
{
    public const int PipelineOrder = 50;

    public int Order => PipelineOrder;

    public void Configure(IApplicationBuilder application)
    {
        ArgumentNullException.ThrowIfNull(application);

        application.UseMiddleware<CrawlerRequestLogMiddleware>();
    }
}
