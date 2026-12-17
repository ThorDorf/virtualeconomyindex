using Microsoft.Extensions.DependencyInjection.Extensions;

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
        services.AddSingleton<IDisplayFormatter, DisplayFormatter>();
        services.AddScoped<IDisplayClock, DisplayClock>();
        return services;
    }
}
