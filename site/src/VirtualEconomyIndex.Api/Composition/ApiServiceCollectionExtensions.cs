using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Api.Endpoints.PriceFiles;
using VirtualEconomyIndex.Api.Keys;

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
        services
            .AddOptions<ApiKeyOptions>()
            .Bind(configuration.GetSection(ApiKeyOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services
            .AddOptions<PriceFileOptions>()
            .Bind(configuration.GetSection(PriceFileOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<ApiAnswers>();
        services.AddSingleton<PriceFileStore>();
        services.AddMemoryCache();
        services.AddSingleton<ApiKeyDirectory>();
        services.AddSingleton<ApiUsageCounters>();
        services.AddScoped<IApiKeyService, ApiKeyService>();
        services.AddTransient<IStartupFilter, ApiKeyStartupFilter>();
        services.Configure<RateLimiterOptions>(options => options.AddPolicy<string, ApiRateLimiterPolicy>(ApiRateLimiterPolicy.Name));
        return services;
    }
}
