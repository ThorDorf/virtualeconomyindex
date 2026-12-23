using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Statistics.Topic;

/// <summary>Registers the statistics pages and the short code that quotes their figures (WEB-050).</summary>
public sealed class StatisticsTopicModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddStatisticsTopic(configuration);
    }
}
