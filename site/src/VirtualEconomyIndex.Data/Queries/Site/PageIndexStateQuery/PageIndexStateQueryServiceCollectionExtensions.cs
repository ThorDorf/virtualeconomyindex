using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Site;
#pragma warning restore IDE0130

public static class PageIndexStateQueryServiceCollectionExtensions
{
    public static IServiceCollection AddPageIndexStateQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.AddScoped<IPageIndexStateQuery, PageIndexStateQuery>();
        return services;
    }
}
