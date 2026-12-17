using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Seo.Robots;

/// <summary>Places <see cref="ForcedNoIndexMiddleware"/> at order 100 of the SEO pipeline (rule S3).</summary>
public sealed class ForcedNoIndexMiddlewareRegistration : ISeoMiddlewareRegistration
{
    public const int PipelineOrder = 100;

    public int Order => PipelineOrder;

    public void Configure(IApplicationBuilder application)
    {
        ArgumentNullException.ThrowIfNull(application);

        application.UseMiddleware<ForcedNoIndexMiddleware>();
    }
}
