using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Disclosure;

public static class DisclosureServiceCollectionExtensions
{
    /// <summary>Registers the paying-marketplace list provider. The tag helpers are found by assembly scanning.</summary>
    public static IServiceCollection AddAffiliateDisclosure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddLocalization();
        services.TryAddSingleton<IPayingMarketplaceListProvider, PayingMarketplaceListProvider>();
        return services;
    }
}
