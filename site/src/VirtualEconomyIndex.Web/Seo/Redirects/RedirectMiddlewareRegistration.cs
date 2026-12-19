using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Seo.Redirects;

/// <summary>Places <see cref="RedirectMiddleware"/> at order 200 of the SEO pipeline, before the canonical path middleware.</summary>
public sealed class RedirectMiddlewareRegistration : ISeoMiddlewareRegistration
{
    public const int PipelineOrder = 200;

    public int Order => PipelineOrder;

    public void Configure(IApplicationBuilder application)
    {
        ArgumentNullException.ThrowIfNull(application);

        application.UseMiddleware<RedirectMiddleware>();
    }
}
