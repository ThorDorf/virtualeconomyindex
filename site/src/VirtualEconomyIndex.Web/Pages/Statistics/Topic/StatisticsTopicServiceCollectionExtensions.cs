using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Statistics.Topic;

public static class StatisticsTopicServiceCollectionExtensions
{
    public static IServiceCollection AddStatisticsTopic(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLocalization();
        services.AddStatisticsQuery(configuration);
        services
            .AddOptions<StatisticsPageOptions>()
            .Bind(configuration.GetSection(StatisticsPageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddScoped<StatisticFigureText>();
        services.AddScoped<IndexCloseStageBuilder>();
        services.AddScoped<StatisticsStageBuilder>();
        services.AddScoped<StatisticsPicturesBuilder>();
        services.AddScoped<StatisticsCardsBuilder>();
        services.AddScoped<IShortCodeResolver, StatisticShortCodeResolver>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, StatisticsNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, StatisticsSitemapPathSource>());
        return services;
    }
}
