using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Home;

public static class HomePageQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IHomePageQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddHomePageQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services
            .AddOptions<HomePageQueryOptions>()
            .Bind(configuration.GetSection(HomePageQueryOptions.SectionName))
            .Validate(options => options.TopItemClassKeys.Length > 0, "HomePage:TopItemClassKeys must name at least one item class.");
        services.TryAddScoped<IHomePageQuery, HomePageQuery>();
        return services;
    }
}
