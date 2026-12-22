using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Components.AdvertisingSlot;

namespace VirtualEconomyIndex.Web.Features.Advertising.HousePromotions;

public sealed class HousePromotionsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddOptions<HousePromotionOptions>()
            .Configure(options => configuration.GetSection(HousePromotionOptions.SectionName).Bind(options.Promotions))
            .Validate(
                options => options.Promotions.Values.All(promotion => promotion.ActionUrl.StartsWith('/') && !promotion.ActionUrl.StartsWith("//", StringComparison.Ordinal)),
                "The ActionUrl of every promotion under Advertising:HousePromotions must be a path on this site.")
            .Validate(options => options.Promotions.Values.Any(promotion => promotion.RequiredFeature.Length == 0), "Advertising:HousePromotions needs a promotion without a RequiredFeature.")
            .ValidateOnStart();
        services.AddScoped<DefaultHousePromotionProvider>();
        services.Replace(ServiceDescriptor.Scoped<IHousePromotionProvider, ConfiguredHousePromotionProvider>());
    }
}
