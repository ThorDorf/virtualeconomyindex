using VirtualEconomyIndex.Web.Seo.Crawlers;
using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Seo.CrawlerLogging;

public static class CrawlerLoggingServiceCollectionExtensions
{
    public static IServiceCollection AddSeoCrawlerLogging(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<CrawlerRequestLogOptions>()
            .Bind(configuration.GetSection(CrawlerRequestLogOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSeoCrawlers(configuration);
        services.AddSingleton<ISeoMiddlewareRegistration, CrawlerRequestLogMiddlewareRegistration>();
        return services;
    }
}
