using System.Text;
using System.Xml.Linq;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Tests.Seo.Sitemaps;

public sealed class SitemapXmlWriterTests
{
    private static readonly XNamespace Sitemap = SitemapXmlWriter.SitemapNamespace;
    private static readonly XNamespace Alternate = SitemapXmlWriter.AlternateNamespace;

    private static SitemapXmlWriter CreateWriter(int maximumUrlsPerFile = 10000, params ISitemapAlternateProvider[] alternateProviders) =>
        new(
            new AbsoluteUrlBuilder(Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" })),
            Options.Create(new SitemapOptions { MaximumUrlsPerFile = maximumUrlsPerFile }),
            alternateProviders);

    private static async IAsyncEnumerable<SitemapUrl> ToAsync(IEnumerable<SitemapUrl> urls)
    {
        foreach (var url in urls)
        {
            yield return url;
            await Task.Yield();
        }
    }

    private static async Task<byte[]> WriteUrlSetAsync(SitemapXmlWriter writer, params SitemapUrl[] urls)
    {
        using var stream = new MemoryStream();
        await writer.WriteUrlSetAsync(stream, ToAsync(urls));
        return stream.ToArray();
    }

    [Fact]
    public async Task The_index_lists_each_file_with_an_absolute_location_and_lastmod()
    {
        using var stream = new MemoryStream();
        await CreateWriter().WriteIndexAsync(stream, [new SitemapFile("static-1.xml", new DateTime(2026, 12, 1, 8, 30, 15, DateTimeKind.Utc))]);

        var document = XDocument.Parse(Encoding.UTF8.GetString(stream.ToArray()));
        var entry = Assert.Single(document.Root!.Elements(Sitemap + "sitemap"));
        Assert.Equal(Sitemap + "sitemapindex", document.Root.Name);
        Assert.Equal("https://virtualeconomyindex.com/sitemaps/static-1.xml", entry.Element(Sitemap + "loc")!.Value);
        Assert.Equal("2026-12-01T08:30:15Z", entry.Element(Sitemap + "lastmod")!.Value);
    }

    [Fact]
    public async Task An_empty_index_is_a_valid_empty_sitemapindex()
    {
        using var stream = new MemoryStream();
        await CreateWriter().WriteIndexAsync(stream, []);

        var document = XDocument.Parse(Encoding.UTF8.GetString(stream.ToArray()));
        Assert.Equal(Sitemap + "sitemapindex", document.Root!.Name);
        Assert.Empty(document.Root.Elements());
    }

    [Fact]
    public async Task A_url_set_has_loc_and_lastmod_only_in_the_sitemap_namespace()
    {
        var bytes = await WriteUrlSetAsync(CreateWriter(), new SitemapUrl("/cs2/items/ak-47-redline/", new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc)));

        var document = XDocument.Parse(Encoding.UTF8.GetString(bytes));
        var url = Assert.Single(document.Root!.Elements(Sitemap + "url"));
        Assert.Equal(Sitemap + "urlset", document.Root.Name);
        Assert.Equal(["loc", "lastmod"], url.Elements().Select(element => element.Name.LocalName));
        Assert.Equal("https://virtualeconomyindex.com/cs2/items/ak-47-redline/", url.Element(Sitemap + "loc")!.Value);
        Assert.Equal("2026-12-02T00:00:00Z", url.Element(Sitemap + "lastmod")!.Value);
        var text = Encoding.UTF8.GetString(bytes);
        Assert.DoesNotContain("priority", text, StringComparison.Ordinal);
        Assert.DoesNotContain("changefreq", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_output_is_utf8_without_a_byte_order_mark()
    {
        var bytes = await WriteUrlSetAsync(CreateWriter());

        Assert.NotEqual(0xEF, bytes[0]);
        Assert.StartsWith("<?xml", Encoding.UTF8.GetString(bytes), StringComparison.Ordinal);
        Assert.Contains("encoding=\"utf-8\"", Encoding.UTF8.GetString(bytes), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_local_time_is_written_as_universal_time()
    {
        var local = new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc).ToLocalTime();
        var bytes = await WriteUrlSetAsync(CreateWriter(), new SitemapUrl("/a/", local));

        var document = XDocument.Parse(Encoding.UTF8.GetString(bytes));
        Assert.Equal("2026-12-02T12:00:00Z", document.Descendants(Sitemap + "lastmod").Single().Value);
    }

    [Fact]
    public async Task The_limit_per_file_is_enforced()
    {
        var urls = Enumerable.Range(1, 3).Select(number => new SitemapUrl($"/page-{number}/", DateTime.UnixEpoch)).ToArray();

        await WriteUrlSetAsync(CreateWriter(maximumUrlsPerFile: 3), urls);
        await Assert.ThrowsAsync<InvalidOperationException>(() => WriteUrlSetAsync(CreateWriter(maximumUrlsPerFile: 2), urls));
    }

    [Fact]
    public async Task Alternates_add_the_xhtml_namespace_and_one_link_each()
    {
        var provider = new FakeAlternateProvider();
        var bytes = await WriteUrlSetAsync(CreateWriter(10000, provider), new SitemapUrl("/about/", DateTime.UnixEpoch));

        var document = XDocument.Parse(Encoding.UTF8.GetString(bytes));
        var links = document.Descendants(Alternate + "link").ToList();
        Assert.Equal(2, links.Count);
        Assert.All(links, link => Assert.Equal("alternate", link.Attribute("rel")!.Value));
        Assert.Equal("de", links[0].Attribute("hreflang")!.Value);
        Assert.Equal("https://virtualeconomyindex.com/de/about/", links[0].Attribute("href")!.Value);
        Assert.Equal("x-default", links[1].Attribute("hreflang")!.Value);
    }

    [Fact]
    public async Task Without_an_alternate_provider_no_xhtml_namespace_is_written()
    {
        var bytes = await WriteUrlSetAsync(CreateWriter(), new SitemapUrl("/about/", DateTime.UnixEpoch));

        Assert.DoesNotContain("xhtml", Encoding.UTF8.GetString(bytes), StringComparison.Ordinal);
    }

    private sealed class FakeAlternateProvider : ISitemapAlternateProvider
    {
        public IReadOnlyList<SitemapAlternate> GetAlternates(string path) =>
            [new SitemapAlternate("de", "/de" + path), new SitemapAlternate("x-default", path)];
    }
}
