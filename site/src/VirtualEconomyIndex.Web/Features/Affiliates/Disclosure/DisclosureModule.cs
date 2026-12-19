using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Disclosure;

/// <summary>Registers the affiliate disclosure and the paying-marketplace list.</summary>
public sealed class DisclosureModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddAffiliateDisclosure();
    }
}
