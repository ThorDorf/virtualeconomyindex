#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

public static class DailyClosesQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IDailyClosesQuery"/> (scoped). Safe to call many times.</summary>
    public static IServiceCollection AddDailyClosesQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.TryAddScoped<IDailyClosesQuery, DailyClosesQuery>();
        return services;
    }
}
