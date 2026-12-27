using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.LastDay;

/// <summary>Registers the last 24 hours of an item.</summary>
public sealed class LastDayModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<LastDayOptions>()
            .Bind(configuration.GetSection(LastDayOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, LastDaySection>());
    }
}
