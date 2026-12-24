using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.ProfileSections;

/// <summary>Registers the later sections of the marketplace profile (task WEB-037).</summary>
public sealed class ProfileSectionsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<MarketplaceProfileContext>, CalculatorSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<MarketplaceProfileContext>, ReviewSection>());
    }
}
