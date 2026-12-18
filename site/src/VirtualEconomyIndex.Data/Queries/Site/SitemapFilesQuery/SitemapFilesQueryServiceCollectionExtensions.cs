using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace VirtualEconomyIndex.Data.Queries.Site;

public static class SitemapFilesQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="ISitemapFilesQuery"/> and the query infrastructure it uses.</summary>
    public static IServiceCollection AddSitemapFilesQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.AddScoped<ISitemapFilesQuery, SitemapFilesQuery>();
        return services;
    }
}
