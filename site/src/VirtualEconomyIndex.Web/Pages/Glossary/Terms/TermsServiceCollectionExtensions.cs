using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Terms;

public static class TermsServiceCollectionExtensions
{
    public static IServiceCollection AddGlossaryTerms(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddLocalization();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, GlossaryNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, GlossarySitemapPathSource>());
        return services;
    }
}
