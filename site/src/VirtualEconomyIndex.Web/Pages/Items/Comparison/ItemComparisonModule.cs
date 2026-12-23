using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Comparison;

/// <summary>Registers "Compare with" on the item page and the variant page (task WEB-075).</summary>
public sealed class ItemComparisonModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ItemComparisonOptions>()
            .Bind(configuration.GetSection(ItemComparisonOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.AddComparisonItemQuery(configuration);
        services.AddPriceHistoryQuery(configuration);
        services.AddIndexListQuery(configuration);
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, ItemComparisonSection>());
    }
}
