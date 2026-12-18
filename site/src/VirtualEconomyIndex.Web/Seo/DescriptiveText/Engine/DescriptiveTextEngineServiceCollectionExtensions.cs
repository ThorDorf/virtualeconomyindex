namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

public static class DescriptiveTextEngineServiceCollectionExtensions
{
    public static IServiceCollection AddDescriptiveTextEngine(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLocalization();
        services.AddScoped(typeof(IDataSummaryBuilder<>), typeof(DataSummaryBuilder<>));
        return services;
    }
}
