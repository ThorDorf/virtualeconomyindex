using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.TradingCardCopies;

/// <summary>Registers the section with the cards that carry the same name and number.</summary>
public sealed class TradingCardCopiesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddOptions<TradingCardCopiesOptions>().Bind(configuration.GetSection(TradingCardCopiesOptions.SectionName));
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, TradingCardCopiesSection>());
    }
}
