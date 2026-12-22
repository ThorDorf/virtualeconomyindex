using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Search.Results;

/// <summary>Registers the search results page (task WEB-043).</summary>
public sealed class ResultsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSearchResultsPage(configuration);
    }
}
