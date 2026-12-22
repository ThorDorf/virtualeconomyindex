using VirtualEconomyIndex.Web.Features.Consent.GoogleAnalytics;

namespace VirtualEconomyIndex.Web.Features.Consent;

public static class ConsentServiceCollectionExtensions
{
    public static IServiceCollection AddConsent(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ConsentOptions>()
            .Bind(configuration.GetSection(ConsentOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services
            .AddOptions<GoogleAnalyticsOptions>()
            .Bind(configuration.GetSection(GoogleAnalyticsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
