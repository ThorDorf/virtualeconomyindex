using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

public static class SearchQueryServiceCollectionExtensions
{
    public static IServiceCollection AddSearchQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.AddOptions<SearchQueryOptions>().Bind(configuration.GetSection(SearchQueryOptions.SectionName));
        services.AddSingleton<SearchNicknames>();
        services.AddScoped<ISearchQuery, SearchQuery>();
        services.AddScoped<ISearchNeighbourQuery, SearchNeighbourQuery>();
        return services;
    }
}
