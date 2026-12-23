using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Pricing.PriceConfirmation;
using VirtualEconomyIndex.Web.Pages.SealedBoxes.List;

namespace VirtualEconomyIndex.Web.Pages.SealedBoxes;

/// <summary>Registers the lists of sealed boxes by set and their shop prices.</summary>
public sealed class SealedBoxModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<SealedBoxOptions>()
            .Bind(configuration.GetSection(SealedBoxOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => options.Games.Values.SelectMany(kinds => kinds.Values).SelectMany(kind => kind.ShopPrices).All(price => options.Sources.ContainsKey(price.Source) && price.Price > 0m),
                "Every shop price needs a price and one of the sources.")
            .ValidateOnStart();
        services.Configure<RouteOptions>(options => options.ConstraintMap[SealedBoxRouteConstraint.Name] = typeof(SealedBoxRouteConstraint));
        services.AddPriceConfirmation(configuration);
        services.TryAddSingleton<SealedBoxReader>();
        services.TryAddScoped<SealedBoxRowBuilder>();
    }
}
