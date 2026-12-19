using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Indexes;

public static class IndexValuesQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IIndexValuesQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddIndexValuesQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.TryAddScoped<IIndexValuesQuery, IndexValuesQuery>();
        return services;
    }
}
