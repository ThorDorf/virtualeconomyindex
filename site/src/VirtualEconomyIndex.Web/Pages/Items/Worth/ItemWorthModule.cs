using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Worth;

/// <summary>Registers "One … is worth" on the item page.</summary>
public sealed class ItemWorthModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<ItemWorthOptions>()
            .Bind(configuration.GetSection(ItemWorthOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.AddGameListQuery(configuration);
        services.AddMarketMapQuery(configuration);
        services.TryAddSingleton<KnownItems>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, ItemWorthSection>());
    }
}
