#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Content;

public static class UpdatePageQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IUpdatePageQuery"/> (scoped) and the query infrastructure. Safe to call many times.</summary>
    public static IServiceCollection AddUpdatePageQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services
            .AddOptions<UpdatePageMoversOptions>()
            .Bind(configuration.GetSection(UpdatePageMoversOptions.SectionName))
            .Validate(
                options => options.MinimumPrice >= 0 && options.MinimumMarketplaces >= 0,
                "Movers:MinimumPrice and Movers:MinimumMarketplaces must not be negative.");
        services.TryAddScoped<IUpdatePageQuery, UpdatePageQuery>();
        return services;
    }
}
