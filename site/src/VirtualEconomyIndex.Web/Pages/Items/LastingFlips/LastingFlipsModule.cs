using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.LastingFlips;

/// <summary>Registers whether the profit of a flip held: the feed, for the item page, and the list.</summary>
public sealed class LastingFlipsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<LastingFlipsOptions>()
            .Bind(configuration.GetSection(LastingFlipsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<LastingFlipsFeed>();
        services.TryAddScoped<LastingFlipsBuilder>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<GameHubContext>, LastingFlipsSection>());
    }
}
