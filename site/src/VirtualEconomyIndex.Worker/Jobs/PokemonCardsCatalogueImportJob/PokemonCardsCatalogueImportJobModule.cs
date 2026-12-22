using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.PokemonCardsCatalogueImportJob;

/// <summary>Registers <see cref="PokemonCardsCatalogueImportJob"/>; found by assembly scanning.</summary>
public sealed class PokemonCardsCatalogueImportJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddPokemonCardsCatalogueImportJob(configuration);
    }
}
