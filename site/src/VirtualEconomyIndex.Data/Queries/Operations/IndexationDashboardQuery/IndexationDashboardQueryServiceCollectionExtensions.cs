using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Operations;
#pragma warning restore IDE0130

public static class IndexationDashboardQueryServiceCollectionExtensions
{
    public static IServiceCollection AddIndexationDashboardQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.AddScoped<IIndexationDashboardQuery, IndexationDashboardQuery>();
        return services;
    }
}
