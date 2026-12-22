using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Methodology.Pages;
using VirtualEconomyIndex.Web.Seo.Sitemaps;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;
using VirtualEconomyIndex.Web.Tests.Components.Navigation;
using static VirtualEconomyIndex.Web.Tests.Pages.Methodology.Pages.MethodologyTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Methodology.Pages;

public sealed class MethodologyRegistrationTests
{
    [Fact]
    public async Task The_footer_entry_is_methodology_under_indexes()
    {
        var entries = await new MethodologyNavigationEntryProvider(FakeNavigationTargetAvailability.Only("/methodology/")).GetEntriesAsync(CancellationToken.None);

        var entry = Assert.Single(entries);
        Assert.Equal(NavigationArea.Footer, entry.Area);
        Assert.Equal("/methodology/", entry.Path);
        Assert.Equal("/indexes/", entry.ParentPath);
        Assert.Equal("Methodology", Localizer<MethodologyNavigationEntryProvider>()[entry.LabelResourceKey].Value);
        Assert.Equal(typeof(MethodologyNavigationEntryProvider), entry.ResourceType);
    }

    [Fact]
    public async Task There_is_no_footer_entry_while_the_hub_is_not_served()
    {
        var entries = await new MethodologyNavigationEntryProvider(FakeNavigationTargetAvailability.None).GetEntriesAsync(CancellationToken.None);

        Assert.Empty(entries);
    }

    [Fact]
    public async Task The_sitemap_lists_the_hub_with_the_change_time_of_its_file()
    {
        var document = Document("/methodology/", "Methodology", updated: new DateOnly(2027, 1, 5));
        var source = new MethodologySitemapPathSource(new FakeDocumentService(document), NullLogger<MethodologySitemapPathSource>.Instance);

        var urls = new List<SitemapUrl>();
        await foreach (var url in source.GetUrlsAsync(CancellationToken.None))
        {
            urls.Add(url);
        }

        Assert.Equal([new SitemapUrl("/methodology/", new DateTime(2027, 1, 5, 0, 0, 0, DateTimeKind.Utc))], urls);
    }

    [Fact]
    public async Task The_sitemap_is_empty_while_the_hub_has_no_document()
    {
        var source = new MethodologySitemapPathSource(new FakeDocumentService(), NullLogger<MethodologySitemapPathSource>.Instance);

        var urls = new List<SitemapUrl>();
        await foreach (var url in source.GetUrlsAsync(CancellationToken.None))
        {
            urls.Add(url);
        }

        Assert.Empty(urls);
    }

    [Fact]
    public async Task The_sitemap_leaves_the_hub_out_when_its_document_cannot_be_read()
    {
        var source = new MethodologySitemapPathSource(new ThrowingDocumentService(), NullLogger<MethodologySitemapPathSource>.Instance);

        var urls = new List<SitemapUrl>();
        await foreach (var url in source.GetUrlsAsync(CancellationToken.None))
        {
            urls.Add(url);
        }

        Assert.Empty(urls);
    }

    [Fact]
    public void The_module_registers_the_provider_and_the_sitemap_source()
    {
        var services = new ServiceCollection();

        new PagesModule().Register(services, new ConfigurationBuilder().Build(), new TestEnvironment());

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(INavigationEntryProvider) && descriptor.ImplementationType == typeof(MethodologyNavigationEntryProvider));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IStaticSitemapPathSource) && descriptor.ImplementationType == typeof(MethodologySitemapPathSource));
    }

    [Theory]
    [InlineData("reference-price", "/methodology/reference-price/")]
    [InlineData("data-sources", "/methodology/data-sources/")]
    public void The_metric_path_is_under_the_hub(string slug, string expected)
    {
        Assert.Equal(expected, MethodologyPaths.Metric(slug));
    }

    private sealed class ThrowingDocumentService : IContentDocumentService
    {
        public Task<ContentDocument?> GetByUrlPathAsync(string urlPath, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The database is unavailable.");

        public Task<IReadOnlyList<ContentSummary>> ListAsync(ContentType contentType, int pageNumber, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The database is unavailable.");
    }

    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
