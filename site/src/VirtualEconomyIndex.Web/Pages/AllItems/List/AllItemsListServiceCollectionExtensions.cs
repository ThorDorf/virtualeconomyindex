namespace VirtualEconomyIndex.Web.Pages.AllItems.List;

public static class AllItemsListServiceCollectionExtensions
{
    /// <summary>Registers the text of the page and its options, which have defaults and need no configuration file.</summary>
    public static IServiceCollection AddAllItemsList(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLocalization();
        services.AddSingleton<AllItemsWallBuilder>();
        services
            .AddOptions<AllItemsListOptions>()
            .Bind(configuration.GetSection(AllItemsListOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
