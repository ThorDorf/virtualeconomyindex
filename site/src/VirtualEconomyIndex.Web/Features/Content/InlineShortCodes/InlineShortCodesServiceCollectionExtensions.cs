using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

public static class InlineShortCodesServiceCollectionExtensions
{
    /// <summary>Binds <see cref="InlineShortCodeOptions"/> and registers one scoped resolver for each inline code name.</summary>
    public static IServiceCollection AddContentInlineShortCodes(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<InlineShortCodeOptions>()
            .Bind(configuration.GetSection(InlineShortCodeOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<InlineValueHtml>();
        services.TryAddScoped<CurrentPriceFilter>();

        services.AddScoped<IShortCodeResolver, PriceShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, LowestAskShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, ChangeShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, CasePriceShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, CaseExpectedValueShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, CaseReturnShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, KeyPriceShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, IndexValueShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, IndexChangeShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, IndexBaseDateShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, MarketCapitalisationShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, FeeShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, FeeCheckedShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, CountShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, FirstObservationDateShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, AsOfShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, MarketplaceLinkShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, StatTrakShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, TrainingShortCodeResolver>();
        return services;
    }
}
