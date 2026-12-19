namespace VirtualEconomyIndex.Web.Seo.StructuredData.ProfilePage;

public static class StructuredDataProfilePageServiceCollectionExtensions
{
    public static IServiceCollection AddStructuredDataProfilePage(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSingleton<IProfilePageNodeBuilder, ProfilePageNodeBuilder>();
        return services;
    }
}
