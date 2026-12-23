using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public static class GameShowpieceQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IGameShowpieceQuery"/> (scoped), its options and what it reads from.</summary>
    public static IServiceCollection AddGameShowpieceQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services.AddGameListQuery(configuration);
        services
            .AddOptions<GameShowpieceQueryOptions>()
            .Bind(configuration.GetSection(GameShowpieceQueryOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IGameShowpieceQuery, GameShowpieceQuery>();
        return services;
    }
}
