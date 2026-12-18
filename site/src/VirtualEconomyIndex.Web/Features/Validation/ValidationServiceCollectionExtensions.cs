using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Validation.Counter;

namespace VirtualEconomyIndex.Web.Features.Validation;

public static class ValidationServiceCollectionExtensions
{
    public static IServiceCollection AddValidation(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ValidationOptions>()
            .Bind(configuration.GetSection(ValidationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<ValidationOptions>, ValidationOptionsValidator>();
        services.AddSingleton<IConfigureOptions<RateLimiterOptions>, ValidationRateLimiterSetup>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(new CrawlerUserAgentFilter(configuration));
        services.AddSingleton<IValidationEventWriter, ValidationEventWriter>();
        return services;
    }
}

/// <summary>Adds the named limiter of <c>POST /validation/events/</c>: one fixed window per address; the address is only a partition key in memory.</summary>
internal sealed class ValidationRateLimiterSetup(IOptions<ValidationOptions> options) : IConfigureOptions<RateLimiterOptions>
{
    public void Configure(RateLimiterOptions rateLimiterOptions)
    {
        ArgumentNullException.ThrowIfNull(rateLimiterOptions);

        var limit = options.Value.EventRateLimit;
        rateLimiterOptions.AddPolicy(ValidationOptions.RateLimiterPolicyName, context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown-address",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limit.PermitLimit,
                Window = TimeSpan.FromSeconds(limit.WindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true,
            }));
    }
}
