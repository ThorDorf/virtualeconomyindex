using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.TradingCardSelling;

/// <summary>Registers the section that says where a card can be sold and what is left of the price.</summary>
public sealed class TradingCardSellingModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddOptions<TradingCardSellingOptions>().Bind(configuration.GetSection(TradingCardSellingOptions.SectionName));
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, TradingCardSellingSection>());
    }
}
