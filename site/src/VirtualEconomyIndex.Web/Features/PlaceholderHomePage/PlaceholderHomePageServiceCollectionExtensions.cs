namespace VirtualEconomyIndex.Web.Features.PlaceholderHomePage;

public static class PlaceholderHomePageServiceCollectionExtensions
{
    public static IServiceCollection AddPlaceholderHomePage(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<PlaceholderHomePageOptions>()
            .Bind(configuration.GetSection(PlaceholderHomePageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
