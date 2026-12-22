using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.PokemonCardsHistoryImportJob;

/// <summary>Registers <see cref="PokemonCardsHistoryImportJob"/>; found by assembly scanning.</summary>
public sealed class PokemonCardsHistoryImportJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddPokemonCardsHistoryImportJob(configuration);
    }
}
