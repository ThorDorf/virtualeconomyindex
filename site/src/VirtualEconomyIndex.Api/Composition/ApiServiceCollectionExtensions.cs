using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace VirtualEconomyIndex.Api.Composition;

public static class ApiServiceCollectionExtensions
{
    public static IServiceCollection AddPublicApi(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ApiOptions>()
            .Bind(configuration.GetSection(ApiOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<ApiAnswers>();
        services.Configure<RateLimiterOptions>(options => options.AddPolicy<string, ApiRateLimiterPolicy>(ApiRateLimiterPolicy.Name));
        return services;
    }
}
