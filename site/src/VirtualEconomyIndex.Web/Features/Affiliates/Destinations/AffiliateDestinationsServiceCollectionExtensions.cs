using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

public static class AffiliateDestinationsServiceCollectionExtensions
{
    public static IServiceCollection AddAffiliateDestinations(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<AffiliateDestinationOptions>()
            .Configure(options => configuration.GetSection(AffiliateDestinationOptions.SectionName).Bind(options.Marketplaces))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<AffiliateDestinationOptions>>(_ => new AffiliateDestinationOptionsValidator(configuration));
        services.TryAddScoped<IAffiliateMarketplaceStore, AffiliateMarketplaceStore>();
        services.TryAddScoped<IAffiliateDestinationBuilder, AffiliateDestinationBuilder>();
        return services;
    }
}
