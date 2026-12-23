using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Advertising.Options;
using VirtualEconomyIndex.Web.Features.Consent.GoogleAnalytics;

namespace VirtualEconomyIndex.Web.Features.SecurityHeaders;

public static class SecurityHeadersServiceCollectionExtensions
{
    public static IServiceCollection AddSecurityHeaders(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<SecurityHeadersOptions>()
            .Bind(configuration.GetSection(SecurityHeadersOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton(provider => SecurityHeaderValues.Create(
            provider.GetRequiredService<IOptions<SecurityHeadersOptions>>().Value,
            provider.GetRequiredService<IOptions<AdvertisingOptions>>().Value.ShowsNetwork,
            provider.GetRequiredService<IConfiguration>().GetValue<bool>(GoogleAnalyticsOptions.EnabledKey)));
        services.AddTransient<IStartupFilter, SecurityHeadersStartupFilter>();
        return services;
    }
}
