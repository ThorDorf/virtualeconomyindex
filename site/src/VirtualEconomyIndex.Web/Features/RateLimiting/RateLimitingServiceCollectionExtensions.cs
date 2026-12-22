using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;

namespace VirtualEconomyIndex.Web.Features.RateLimiting;

public static class RateLimitingServiceCollectionExtensions
{
    public static IServiceCollection AddSiteRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<RateLimitingOptions>()
            .Configure(options => configuration.GetSection(RateLimitingOptions.SectionName).Bind(options.Limiters))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<RateLimitingOptions>, RateLimitingOptionsValidator>();
        services.TryAddSingleton<LinkGraphCrawlerCredential>();
        services.AddSingleton<IConfigureOptions<RateLimiterOptions>, RateLimiterOptionsSetup>();
        services.AddSingleton<IRateLimitGate, RateLimitGate>();
        return services;
    }
}
