using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Seo.Redirects;

public static class RedirectsServiceCollectionExtensions
{
    /// <summary>
    /// Registers the redirect table, the <c>Redirects</c> options and the redirect middleware. The canonical path resolver
    /// comes from <c>AddUrlNormalisation</c> (SEO-005).
    /// </summary>
    public static IServiceCollection AddRedirects(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<RedirectsOptions>()
            .Bind(configuration.GetSection(RedirectsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IRedirectTable, RedirectTable>();
        services.AddSingleton<ISeoMiddlewareRegistration, RedirectMiddlewareRegistration>();
        return services;
    }
}
