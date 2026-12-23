using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Learn.Articles;

/// <summary>Registers the learn hub and the article pages (WEB-041).</summary>
public sealed class ArticlesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLearnArticles(configuration);
    }
}
