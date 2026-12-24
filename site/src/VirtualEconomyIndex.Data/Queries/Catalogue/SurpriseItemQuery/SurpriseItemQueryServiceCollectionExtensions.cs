using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public static class SurpriseItemQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="ISurpriseItemQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddSurpriseItemQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services
            .AddOptions<SurpriseItemQueryOptions>()
            .Bind(configuration.GetSection(SurpriseItemQueryOptions.SectionName))
            .Validate(options => options.IsValid(), "SurpriseItems: PoolSize and MinimumHistoryDays must be above 0 and no number may be negative.")
            .ValidateOnStart();
        services.TryAddScoped<ISurpriseItemQuery, SurpriseItemQuery>();
        return services;
    }
}
