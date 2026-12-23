using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.ColourWalls;

/// <summary>Registers the walls of items that have a colour of their own.</summary>
public sealed class ColourWallsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<ColourWallOptions>()
            .Bind(configuration.GetSection(ColourWallOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.AddColourWallQuery(configuration);
        services.TryAddScoped<ColourWallReader>();
    }
}
