using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Items.Analytics;

/// <summary>Registers the page with every chart of an item.</summary>
public sealed class ItemAnalyticsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<ItemAnalyticsOptions>()
            .Bind(configuration.GetSection(ItemAnalyticsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.TryAddScoped<AnalyticsPartnerReader>();
        services.TryAddScoped<ItemAnalyticsBuilder>();
    }
}
