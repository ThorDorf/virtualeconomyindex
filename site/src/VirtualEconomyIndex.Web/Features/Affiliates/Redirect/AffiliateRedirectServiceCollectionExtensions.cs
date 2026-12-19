using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

public static class AffiliateRedirectServiceCollectionExtensions
{
    public static IServiceCollection AddAffiliateRedirect(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<AffiliateRedirectOptions>()
            .Bind(configuration.GetSection(AffiliateRedirectOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<DailySaltedAddressHasher>();
        services.TryAddSingleton<CrawlerUserAgentDetector>();
        services.TryAddScoped<IAffiliateRedirectVariantResolver, AffiliateRedirectVariantResolver>();
        services.TryAddScoped<IAffiliateClickWriter, AffiliateClickWriter>();
        return services;
    }
}
