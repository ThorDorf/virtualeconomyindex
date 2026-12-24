using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Pipeline;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Stories;

/// <summary>Registers the page for viewers of our short videos and the ways that lead to it.</summary>
public sealed class StoriesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services
            .AddOptions<StoryOptions>()
            .Bind(configuration.GetSection(StoryOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<StoryOptions>, StoryOptionsValidator>());
        services.AddWatchedItemsQuery(configuration);
        services.TryAddScoped<StoryReader>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<HomePageContext>, HomeStorySection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, StoriesSitemapPathSource>());
        services.AddSingleton<ISeoMiddlewareRegistration, StoryLandingMiddlewareRegistration>();
    }
}
