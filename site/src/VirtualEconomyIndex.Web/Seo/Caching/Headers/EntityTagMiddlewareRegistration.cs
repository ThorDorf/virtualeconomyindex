using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Seo.Caching.Headers;

/// <summary>Adds <see cref="EntityTagMiddleware"/> to the SEO pipeline with the fixed order 400 (rule S3).</summary>
public sealed class EntityTagMiddlewareRegistration : ISeoMiddlewareRegistration
{
    public const int MiddlewareOrder = 400;

    public int Order => MiddlewareOrder;

    public void Configure(IApplicationBuilder application)
    {
        ArgumentNullException.ThrowIfNull(application);
        application.UseMiddleware<EntityTagMiddleware>();
    }
}
