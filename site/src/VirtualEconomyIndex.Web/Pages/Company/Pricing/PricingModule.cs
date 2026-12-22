using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Company.Pricing;

/// <summary>Registers the pricing page (task WEB-053).</summary>
public sealed class PricingModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddCompanyPricing(configuration);
    }
}
