namespace VirtualEconomyIndex.Web.Pages.Tools.Shared.ItemSuggestions;

public static class ToolItemSuggestionsServiceCollectionExtensions
{
    public static IServiceCollection AddToolItemSuggestions(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ToolItemSuggestionsOptions>()
            .Bind(configuration.GetSection(ToolItemSuggestionsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
