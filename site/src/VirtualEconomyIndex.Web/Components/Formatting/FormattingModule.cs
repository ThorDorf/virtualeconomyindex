using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Components.Formatting;

/// <summary>Registers <see cref="IDisplayFormatter"/>; found by assembly scanning, so no central list is edited.</summary>
public sealed class FormattingModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddFormatting(configuration);
    }
}
