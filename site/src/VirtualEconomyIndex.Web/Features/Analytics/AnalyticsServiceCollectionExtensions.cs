using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Features.Analytics;

public static class AnalyticsServiceCollectionExtensions
{
    /// <summary>Registers the page-view counter, and nothing at all when <c>Analytics:PageViewCounter:Enabled</c> is false.</summary>
    public static IServiceCollection AddAnalyticsPageViewCounter(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(PageViewCounterOptions.SectionName);
        var bound = new PageViewCounterOptions();
        section.Bind(bound);
        if (!bound.Enabled)
        {
            return services;
        }

        services
            .AddOptions<PageViewCounterOptions>()
            .Bind(section)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<PageViewCounterStore>();
        services.AddSingleton(new PageViewCrawlerFilter(configuration));
        services.AddSingleton<PageViewCounterFlusher>();
        services.AddSingleton<ISeoMiddlewareRegistration, PageViewCounterMiddlewareRegistration>();
        return services;
    }
}
