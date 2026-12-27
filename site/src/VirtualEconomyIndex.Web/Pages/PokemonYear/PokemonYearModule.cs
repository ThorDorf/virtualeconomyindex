using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.PokemonYear;

/// <summary>Registers the ranking of Pokémon by what their cards did in 2026.</summary>
public sealed class PokemonYearModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<PokemonYearRanking>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, PokemonYearSitemapPathSource>());
    }
}
