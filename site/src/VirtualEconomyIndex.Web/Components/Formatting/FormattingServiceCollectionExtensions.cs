using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Routing;

namespace VirtualEconomyIndex.Web.Components.Formatting;

public static class FormattingServiceCollectionExtensions
{
    public static IServiceCollection AddFormatting(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<FreshnessOptions>()
            .Bind(configuration.GetSection(FreshnessOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.AddHttpContextAccessor();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IDisplayFormatter>(serviceProvider => new DisplayFormatter(
            serviceProvider.GetRequiredService<IStringLocalizer<DisplayFormatter>>(),
            serviceProvider.GetRequiredService<IOptions<FreshnessOptions>>(),
            serviceProvider.GetService<IGameSlugCache>() is { } gameSlugCache
                ? new PageCurrency(serviceProvider.GetRequiredService<IHttpContextAccessor>(), gameSlugCache, serviceProvider.GetRequiredService<IConfiguration>())
                : null));
        services.AddScoped<IDisplayClock, DisplayClock>();
        return services;
    }
}
