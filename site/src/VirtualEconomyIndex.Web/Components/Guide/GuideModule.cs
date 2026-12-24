using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Components.Guide;

/// <summary>Registers the guide through the site.</summary>
public sealed class GuideModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLocalization();
        services
            .AddOptions<GuideOptions>()
            .Bind(configuration.GetSection(GuideOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
    }
}
