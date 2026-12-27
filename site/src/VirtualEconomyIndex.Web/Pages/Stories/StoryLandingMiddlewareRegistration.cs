using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Pages.Stories;

/// <summary>Places <see cref="StoryLandingMiddleware"/> at order 210 of the SEO pipeline, after the lasting redirects and before the output cache.</summary>
public sealed class StoryLandingMiddlewareRegistration : ISeoMiddlewareRegistration
{
    public const int PipelineOrder = 210;

    public int Order => PipelineOrder;

    public void Configure(IApplicationBuilder application)
    {
        ArgumentNullException.ThrowIfNull(application);

        application.UseMiddleware<StoryLandingMiddleware>();
    }
}
