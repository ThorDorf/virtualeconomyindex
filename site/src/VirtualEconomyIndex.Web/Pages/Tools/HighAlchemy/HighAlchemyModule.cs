using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.HighAlchemy;

public sealed class HighAlchemyModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        foreach (var game in configuration.GetSection(TableShortCodeOptions.SectionName + ":" + nameof(TableShortCodeOptions.HighAlchemy)).GetChildren())
        {
            services.AddSingleton<IToolDescriptor>(new HighAlchemyToolDescriptor(game.Key));
        }

        services.AddScoped<IToolHighlight, HighAlchemyHighlight>();
    }
}
