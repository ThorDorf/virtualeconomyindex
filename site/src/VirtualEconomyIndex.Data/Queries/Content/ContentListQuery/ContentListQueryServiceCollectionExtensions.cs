using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Content;
#pragma warning restore IDE0130

public static class ContentListQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IContentListQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddContentListQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.AddScoped<IContentListQuery, ContentListQuery>();
        return services;
    }
}
