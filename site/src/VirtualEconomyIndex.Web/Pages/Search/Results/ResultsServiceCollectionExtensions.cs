using VirtualEconomyIndex.Data.Queries.Search;

namespace VirtualEconomyIndex.Web.Pages.Search.Results;

public static class ResultsServiceCollectionExtensions
{
    /// <summary>Registers the search results page's options and query (task WEB-043).</summary>
    public static IServiceCollection AddSearchResultsPage(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<SearchPageOptions>()
            .Bind(configuration.GetSection(SearchPageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.AddSearchQuery(configuration);
        return services;
    }
}
