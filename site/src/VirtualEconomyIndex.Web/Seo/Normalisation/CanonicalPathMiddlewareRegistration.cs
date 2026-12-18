using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Seo.Normalisation;

/// <summary>Places <see cref="CanonicalPathMiddleware"/> at order 300 of the SEO pipeline.</summary>
public sealed class CanonicalPathMiddlewareRegistration : ISeoMiddlewareRegistration
{
    public const int PipelineOrder = 300;

    public int Order => PipelineOrder;

    public void Configure(IApplicationBuilder application)
    {
        ArgumentNullException.ThrowIfNull(application);

        application.UseMiddleware<CanonicalPathMiddleware>();
    }
}
