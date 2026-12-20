namespace VirtualEconomyIndex.Web.Features.PublicData.SearchSuggestions;

public static class SearchSuggestionsServiceCollectionExtensions
{
    public static IServiceCollection AddSearchSuggestionsEndpoint(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<SearchSuggestionsOptions>()
            .Bind(configuration.GetSection(SearchSuggestionsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<SearchSuggestionsMapper>();
        return services;
    }
}
