using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Web.Seo.Crawlers;

namespace VirtualEconomyIndex.Web.Tests.Seo.Crawlers;

/// <summary>Binds <c>CrawlerLogs</c> from the real fragment <c>Configuration/Web.SeoCrawlers.json</c>.</summary>
public static class CrawlerListFragment
{
    public static IConfigurationRoot Load() =>
        new ConfigurationBuilder().AddJsonFile(CrawlerFragments.Path("Web.SeoCrawlers.json")).Build();

    public static CrawlerListOptions Bind()
    {
        var options = new CrawlerListOptions();
        Load().GetSection(CrawlerListOptions.SectionName).Bind(options);
        return options;
    }
}
