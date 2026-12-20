using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Company.About;

namespace VirtualEconomyIndex.Web.Tests.Pages.Company.About;

public sealed class CompanyNavigationEntryProviderTests
{
    [Fact]
    public async Task The_footer_has_the_company_heading_with_about_and_contact_links()
    {
        var provider = new CompanyNavigationEntryProvider();

        var entries = await provider.GetEntriesAsync(CancellationToken.None);

        Assert.Equal(3, entries.Count);
        Assert.All(entries, entry => Assert.Equal(NavigationArea.Footer, entry.Area));
        Assert.All(entries, entry => Assert.Equal(typeof(CompanyNavigationEntryProvider), entry.ResourceType));

        var heading = entries[0];
        Assert.Equal("CompanyHeading", heading.LabelResourceKey);
        Assert.Equal("/about/", heading.Path);
        Assert.Equal(70, heading.Order);
        Assert.Null(heading.ParentPath);

        Assert.Equal(("AboutLabel", "/about/", "/about/"), (entries[1].LabelResourceKey, entries[1].Path, entries[1].ParentPath));
        Assert.Equal(("ContactLabel", "/contact/", "/about/"), (entries[2].LabelResourceKey, entries[2].Path, entries[2].ParentPath));
    }

    [Fact]
    public void The_module_registers_the_provider_and_the_sitemap_source()
    {
        var services = new ServiceCollection();

        services.AddCompanyAbout();

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(INavigationEntryProvider) && descriptor.ImplementationType == typeof(CompanyNavigationEntryProvider));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages.IStaticSitemapPathSource));
    }
}
