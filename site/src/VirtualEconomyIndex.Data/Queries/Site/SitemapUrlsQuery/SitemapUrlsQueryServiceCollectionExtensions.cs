using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace VirtualEconomyIndex.Data.Queries.Site;

public static class SitemapUrlsQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="ISitemapUrlsQuery"/> and the query infrastructure it uses.</summary>
    public static IServiceCollection AddSitemapUrlsQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.AddScoped<ISitemapUrlsQuery, SitemapUrlsQuery>();
        return services;
    }
}
