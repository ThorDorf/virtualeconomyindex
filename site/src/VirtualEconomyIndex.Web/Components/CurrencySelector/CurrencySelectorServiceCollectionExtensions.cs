namespace VirtualEconomyIndex.Web.Components.CurrencySelector;

public static class CurrencySelectorServiceCollectionExtensions
{
    public static IServiceCollection AddCurrencySelector(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<CurrencySelectorOptions>()
            .Bind(configuration.GetSection(CurrencySelectorOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
