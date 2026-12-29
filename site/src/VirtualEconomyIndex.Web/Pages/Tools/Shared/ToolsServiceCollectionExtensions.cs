namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

public static class ToolsServiceCollectionExtensions
{
    public static IServiceCollection AddTools(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLocalization();
        services.AddSingleton<ToolCatalogue>();
        services.AddScoped<ToolCards>();
        services.AddScoped<AnsweredToolCards>();
        services.AddScoped<ToolItemPicker>();
        services.AddScoped<ToolShopFinder>();
        services.AddScoped<ToolPageContext>();
        services
            .AddOptions<SteamMarketFeeOptions>()
            .Bind(configuration.GetSection(SteamMarketFeeOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services
            .AddOptions<ToolsOptions>()
            .Bind(configuration.GetSection(ToolsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
