using System.Net;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Seo.Sitemaps;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Seo.Sitemaps;

/// <summary>The sitemap endpoints in the one Web host with fake providers.</summary>
[Trait("Category", "Integration")]
public sealed class SitemapEndpointTests
{
    private static readonly XNamespace Sitemap = SitemapXmlWriter.SitemapNamespace;

    private static WebApplicationFactory<Program> CreateFactory(params ISitemapSectionProvider[] providers) =>
        new HostingWebApplicationFactory().WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            // Only the fake providers: the real ones (static pages of the home page and company pages) read the database.
            services.RemoveAll<ISitemapSectionProvider>();
            foreach (var provider in providers)
            {
                services.AddSingleton(provider);
            }
        }));

    private static readonly DateTime Moment = new(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task With_no_providers_the_index_is_a_valid_empty_sitemapindex()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/sitemap.xml");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = XDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(Sitemap + "sitemapindex", document.Root!.Name);
        Assert.Empty(document.Root.Elements());
    }

    [Fact]
    public async Task The_index_lists_the_files_of_both_providers_ordered_by_file_name_with_absolute_locations()
    {
        using var factory = CreateFactory(
            new FakeProvider("b", ("learn-1.xml", ["/learn/a/"])),
            new FakeProvider("a", ("static-1.xml", ["/about/"]), ("glossary-1.xml", ["/glossary/x/"])));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/sitemap.xml");

        Assert.Equal("application/xml; charset=utf-8", response.Content.Headers.ContentType!.ToString());
        Assert.Equal("public, max-age=3600", response.Headers.CacheControl!.ToString());
        var locations = XDocument.Parse(await response.Content.ReadAsStringAsync())
            .Descendants(Sitemap + "loc").Select(element => element.Value).ToList();
        Assert.Equal(
            [
                "https://virtualeconomyindex.com/sitemaps/glossary-1.xml",
                "https://virtualeconomyindex.com/sitemaps/learn-1.xml",
                "https://virtualeconomyindex.com/sitemaps/static-1.xml",
            ],
            locations);
    }

    [Fact]
    public async Task A_file_with_no_urls_is_omitted_from_the_index()
    {
        using var factory = CreateFactory(new FakeProvider("a", ("full-1.xml", ["/about/"]), ("empty-1.xml", [])));
        using var client = factory.CreateClient();

        var document = XDocument.Parse(await client.GetStringAsync("/sitemap.xml"));

        var location = Assert.Single(document.Descendants(Sitemap + "loc"));
        Assert.EndsWith("/sitemaps/full-1.xml", location.Value, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_file_endpoint_streams_the_urls_of_the_file()
    {
        using var factory = CreateFactory(
            new FakeProvider("a", ("static-1.xml", ["/about/", "/pricing/"])),
            new FakeProvider("b", ("learn-1.xml", ["/learn/a/"])));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/sitemaps/static-1.xml");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/xml; charset=utf-8", response.Content.Headers.ContentType!.ToString());
        Assert.Equal("public, max-age=3600", response.Headers.CacheControl!.ToString());
        var document = XDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(
            ["https://virtualeconomyindex.com/about/", "https://virtualeconomyindex.com/pricing/"],
            document.Descendants(Sitemap + "loc").Select(element => element.Value).ToList());
    }

    [Theory]
    [InlineData("/sitemaps/unknown-1.xml")]
    [InlineData("/sitemaps/UPPER-1.xml")]
    [InlineData("/sitemaps/static-1.txt")]
    [InlineData("/sitemaps/static-1")]
    public async Task An_unknown_or_malformed_file_name_returns_404(string path)
    {
        using var factory = CreateFactory(new FakeProvider("a", ("static-1.xml", ["/about/"])));
        using var client = factory.CreateClient();

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Two_providers_with_the_same_file_name_keep_one_file()
    {
        using var factory = CreateFactory(
            new FakeProvider("a", ("same-1.xml", ["/first/"])),
            new FakeProvider("b", ("same-1.xml", ["/second/"])));
        using var client = factory.CreateClient();

        var index = XDocument.Parse(await client.GetStringAsync("/sitemap.xml"));
        var file = XDocument.Parse(await client.GetStringAsync("/sitemaps/same-1.xml"));

        Assert.Single(index.Descendants(Sitemap + "loc"));
        Assert.Equal("https://virtualeconomyindex.com/first/", Assert.Single(file.Descendants(Sitemap + "loc")).Value);
    }

    private sealed class FakeProvider(string sectionName, params (string FileName, string[] Paths)[] files) : ISitemapSectionProvider
    {
        public string SectionName { get; } = sectionName;

        public Task<IReadOnlyList<SitemapFile>> GetFilesAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<SitemapFile>>(files.Select(file => new SitemapFile(file.FileName, Moment)).ToList());

        public async IAsyncEnumerable<SitemapUrl> GetUrlsAsync(string fileName, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            foreach (var path in files.Single(file => file.FileName == fileName).Paths)
            {
                yield return new SitemapUrl(path, Moment);
                await Task.Yield();
            }
        }
    }
}
