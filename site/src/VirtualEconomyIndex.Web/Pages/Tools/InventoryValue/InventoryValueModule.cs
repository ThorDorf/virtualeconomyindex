using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.InventoryValue;

public sealed class InventoryValueModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<InventoryValueOptions>()
            .Bind(configuration.GetSection(InventoryValueOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<InventoryReader>();

        // A tool without a descriptor has no page and no link anywhere.
        if (configuration.GetValue<bool>(InventoryValueOptions.EnabledKey))
        {
            services.AddSingleton<IToolDescriptor, InventoryValueToolDescriptor>();
        }
    }
}
