namespace VirtualEconomyIndex.Web.Pages.Collections.Collection;

public static class CollectionServiceCollectionExtensions
{
    /// <summary>Registers the collection page's options (task WEB-031).</summary>
    public static IServiceCollection AddCollectionsCollection(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<CollectionPageOptions>()
            .Bind(configuration.GetSection(CollectionPageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        return services;
    }
}
