using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Games.PatienceBoard;

/// <summary>Registers the board of the two prices on the game hub.</summary>
public sealed class PatienceBoardModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<PatienceBoardOptions>()
            .Bind(configuration.GetSection(PatienceBoardOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<GameHubContext>, PatienceBoardSection>());
    }
}
