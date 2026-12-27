using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>
/// Registers the codes that tell an article in pictures. This type is also the marker of the resource file
/// <c>Resources/Features/Content/StoryShortCodes/StoryShortCodesModule.resx</c>.
/// </summary>
public sealed class StoryShortCodesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddScoped<StoryPanelFactory>();
        services.AddScoped<CaseOpeningStory>();
        services.AddScoped<TrainingStory>();
        services.AddScoped<IShortCodeResolver, ItemStoryShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, TimesShortCodeResolver>();
        services.AddSingleton<IShortCodeResolver, EbayShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, CaseStoryShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, AlchemyStoryShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, SaleStoryShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, ThenAndNowShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, AlchemyFigureShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, TrainingPairShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, TrainingFigureShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, CaseOpeningShortCodeResolver>();
    }
}
