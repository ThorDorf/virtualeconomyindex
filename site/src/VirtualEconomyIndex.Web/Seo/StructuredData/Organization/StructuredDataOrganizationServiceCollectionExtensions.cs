namespace VirtualEconomyIndex.Web.Seo.StructuredData.Organization;

public static class StructuredDataOrganizationServiceCollectionExtensions
{
    public static IServiceCollection AddStructuredDataOrganization(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<OrganizationOptions>()
            .Bind(configuration.GetSection(OrganizationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IOrganizationNodeBuilder, OrganizationNodeBuilder>();
        return services;
    }
}
