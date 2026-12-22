using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Company.About;
using VirtualEconomyIndex.Web.Tests.Components.Navigation;

namespace VirtualEconomyIndex.Web.Tests.Pages.Company.About;

public sealed class CompanyNavigationEntryProviderTests
{
    [Fact]
    public async Task The_footer_has_the_company_heading_with_about_and_contact_links()
    {
        var provider = new CompanyNavigationEntryProvider(FakeNavigationTargetAvailability.All);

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
    public async Task A_link_whose_page_is_not_served_is_left_out_and_the_heading_stays()
    {
        var provider = new CompanyNavigationEntryProvider(FakeNavigationTargetAvailability.Only("/contact/"));

        var entries = await provider.GetEntriesAsync(CancellationToken.None);

        Assert.Equal(["CompanyHeading", "ContactLabel"], entries.Select(entry => entry.LabelResourceKey));
    }

    [Fact]
    public async Task Without_a_served_page_only_the_heading_is_supplied()
    {
        var provider = new CompanyNavigationEntryProvider(FakeNavigationTargetAvailability.None);

        var entries = await provider.GetEntriesAsync(CancellationToken.None);

        var heading = Assert.Single(entries);
        Assert.Null(heading.ParentPath);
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
