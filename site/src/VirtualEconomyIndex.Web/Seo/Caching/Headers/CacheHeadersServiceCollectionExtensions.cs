using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Seo.Caching.Headers;

public static class CacheHeadersServiceCollectionExtensions
{
    /// <summary>
    /// Registers the <c>Cache-Control</c> builder, the global <see cref="CacheHeaderPageFilter"/> and the entity tag
    /// middleware. The policy values come from <c>Caching:Policies</c>, bound by the output cache policies (SEO-008).
    /// </summary>
    public static IServiceCollection AddCacheHeaders(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSingleton<ICacheControlHeaderBuilder, CacheControlHeaderBuilder>();
        services.AddSingleton<ISeoMiddlewareRegistration, EntityTagMiddlewareRegistration>();
        services.Configure<MvcOptions>(options => options.Filters.Add<CacheHeaderPageFilter>());
        return services;
    }
}
