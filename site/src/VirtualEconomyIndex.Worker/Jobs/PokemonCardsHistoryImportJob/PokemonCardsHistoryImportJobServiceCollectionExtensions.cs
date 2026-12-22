using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.PokemonCardsHistoryImportJob;

public static class PokemonCardsHistoryImportJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="PokemonCardsHistoryImportJob"/>, its store and its options. The archive client registers itself with the connector.</summary>
    public static IServiceCollection AddPokemonCardsHistoryImportJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<PokemonCardsHistoryImportJobOptions>()
            .Bind(configuration.GetSection(PokemonCardsHistoryImportJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSourceHistoryWriter(configuration);
        services.TryAddScoped<PokemonCardsHistoryImportStore>();
        services.AddBackgroundJob<PokemonCardsHistoryImportJob>();
        return services;
    }
}
