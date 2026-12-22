using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public static class ItemPageQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IItemPageQuery"/> (scoped) and the query infrastructure it uses.</summary>
    public static IServiceCollection AddItemPageQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services
            .AddOptions<RelatedItemsOptions>()
            .Bind(configuration.GetSection(RelatedItemsOptions.SectionName))
            .Validate(options => options.IsValid(), "RelatedItems: CommonWordPercent must lie between 0 and 100 and CommonWordMinimumItems must be positive.")
            .ValidateOnStart();
        services.TryAddScoped<IItemPageQuery, ItemPageQuery>();
        return services;
    }
}
