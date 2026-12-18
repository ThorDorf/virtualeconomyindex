namespace VirtualEconomyIndex.Web.Seo.StructuredData.Case;

public static class StructuredDataCaseServiceCollectionExtensions
{
    public static IServiceCollection AddStructuredDataCase(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<CaseStructuredDataOptions>()
            .Bind(configuration.GetSection(CaseStructuredDataOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<ICaseNodeBuilder, CaseNodeBuilder>();
        return services;
    }
}
