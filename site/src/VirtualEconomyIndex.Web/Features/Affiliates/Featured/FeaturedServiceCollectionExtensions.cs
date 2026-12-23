using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Features.Affiliates.Disclosure;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Featured;

public static class FeaturedServiceCollectionExtensions
{
    /// <summary>Registers the featured-marketplace module, which is off by default. The tag helpers are found by assembly scanning.</summary>
    public static IServiceCollection AddFeaturedMarketplace(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<FeaturedMarketplaceOptions>()
            .Bind(configuration.GetSection(FeaturedMarketplaceOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<FeaturedMarketplaceOptions>, FeaturedMarketplaceOptionsValidator>();

        services.AddOutboundMarketplaceLinks();
        services.AddMarketplaceComparisonQuery(configuration);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<FeaturedPartnerSelector>();
        services.AddSingleton<IFeaturedPartnerSource, FeaturedPartnerSource>();
        // Transient like IHtmlHelper, which holds the view it renders for.
        services.TryAddTransient<FeaturedMarketplaceRenderer>();
        return services;
    }
}
