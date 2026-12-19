using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>Registers the first-party page-view counter (WEB-057) when <c>Analytics:PageViewCounter:Enabled</c> is true.</summary>
public sealed class AnalyticsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddAnalyticsPageViewCounter(configuration);
    }
}
