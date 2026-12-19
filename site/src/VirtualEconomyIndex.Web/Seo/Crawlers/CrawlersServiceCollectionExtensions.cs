using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Seo.Crawlers;

public static class CrawlersServiceCollectionExtensions
{
    /// <summary>
    /// Registers the crawler list <c>CrawlerLogs:Crawlers</c> and <see cref="CrawlerUserAgentClassifier"/>. Every
    /// registration is a <c>TryAdd</c>, so calling this more than once is harmless.
    /// </summary>
    public static IServiceCollection AddSeoCrawlers(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        if (services.Any(descriptor => descriptor.ServiceType == typeof(CrawlerUserAgentClassifier)))
        {
            return services;
        }

        services
            .AddOptions<CrawlerListOptions>()
            .Bind(configuration.GetSection(CrawlerListOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<CrawlerListOptions>, CrawlerListOptionsValidator>());
        services.TryAddSingleton<CrawlerUserAgentClassifier>();
        return services;
    }
}
