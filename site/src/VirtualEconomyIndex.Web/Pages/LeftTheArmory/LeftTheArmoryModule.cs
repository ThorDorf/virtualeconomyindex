using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.LeftTheArmory;

/// <summary>Registers the page about the items that left the Armory.</summary>
public sealed class LeftTheArmoryModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<ArmoryDepartureList>();
        services
            .AddOptions<ArmoryLastChanceOptions>()
            .Bind(configuration.GetSection(ArmoryLastChanceOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, LeftTheArmorySitemapPathSource>());
    }
}
