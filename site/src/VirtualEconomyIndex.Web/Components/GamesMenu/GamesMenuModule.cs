using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>Registers the look of the games in the menu.</summary>
public sealed class GamesMenuModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddScoped<GameFaces>();
        services
            .AddOptions<GamesMenuOptions>()
            .Bind(configuration.GetSection(GamesMenuOptions.SectionName))
            .Validate(options => options.Games.Values.All(game => game is { Drawing.Length: > 0, Tint: >= 0 and < ItemTint.ItemTintColour.HueCount }), "Every game of the menu needs a drawing and a hue step.")
            .ValidateOnStart();
    }
}
