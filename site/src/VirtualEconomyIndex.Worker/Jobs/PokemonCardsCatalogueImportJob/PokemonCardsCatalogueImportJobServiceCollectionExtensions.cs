using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.PokemonCardsCatalogueImportJob;

public static class PokemonCardsCatalogueImportJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="PokemonCardsCatalogueImportJob"/> and its options. The snapshot registers itself with the connector.</summary>
    public static IServiceCollection AddPokemonCardsCatalogueImportJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<PokemonCardsCatalogueImportJobOptions>()
            .Bind(configuration.GetSection(PokemonCardsCatalogueImportJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddExchangeCatalogueWriter();
        services.AddBackgroundJob<PokemonCardsCatalogueImportJob>();
        return services;
    }
}
