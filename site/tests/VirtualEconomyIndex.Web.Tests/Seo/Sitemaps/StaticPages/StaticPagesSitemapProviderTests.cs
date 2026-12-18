using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Site;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo.Sitemaps;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Tests.Seo.Sitemaps.StaticPages;

public sealed class StaticPagesSitemapProviderTests
{
    private static readonly DateTime Early = new(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Late = new(2026, 12, 5, 9, 0, 0, DateTimeKind.Utc);

    private sealed class FakeSource(params SitemapUrl[] urls) : IStaticSitemapPathSource
    {
        public async IAsyncEnumerable<SitemapUrl> GetUrlsAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            foreach (var url in urls)
            {
                yield return url;
            }

            await Task.CompletedTask;
        }
    }

    private sealed class FakePageIndexStateQuery(params string[] pathsWithRows) : IPageIndexStateQuery
    {
        public Task<PageIndexStateReadModel?> GetAsync(string urlPath, CancellationToken cancellationToken)
        {
            if (!pathsWithRows.Contains(urlPath, StringComparer.Ordinal))
            {
                return Task.FromResult<PageIndexStateReadModel?>(null);
            }

            return Task.FromResult<PageIndexStateReadModel?>(new PageIndexStateReadModel(
                1, PageType.Item, 1, 1, urlPath, IndexState.Indexable, true, null, null, null, false, Early, "cs2-items-cohort-01-1.xml"));
        }
    }

    private static StaticPagesSitemapProvider CreateProvider(
        IEnumerable<IStaticSitemapPathSource> sources,
        IPageIndexStateQuery? query = null,
        int maximumUrlsPerFile = 10000) =>
        new(sources, query ?? new FakePageIndexStateQuery(), Options.Create(new SitemapOptions { MaximumUrlsPerFile = maximumUrlsPerFile }));

    private static async Task<List<SitemapUrl>> ReadFileAsync(StaticPagesSitemapProvider provider, string fileName)
    {
        var urls = new List<SitemapUrl>();
        await foreach (var url in provider.GetUrlsAsync(fileName, CancellationToken.None))
        {
            urls.Add(url);
        }

        return urls;
    }

    [Fact]
    public async Task One_source_returning_home_and_about_lists_both_in_static_1()
    {
        var provider = CreateProvider([new FakeSource(new SitemapUrl("/about/", Early), new SitemapUrl("/", Late))]);

        var files = await provider.GetFilesAsync(CancellationToken.None);

        var file = Assert.Single(files);
        Assert.Equal("static-1.xml", file.FileName);
        Assert.Equal(Late, file.LastModifiedUtc);
        var urls = await ReadFileAsync(provider, "static-1.xml");
        Assert.Equal(["/", "/about/"], urls.Select(url => url.Path));
    }

    [Fact]
    public async Task The_union_of_sources_removes_duplicate_paths_and_keeps_the_newest_change()
    {
        var provider = CreateProvider([
            new FakeSource(new SitemapUrl("/about/", Early), new SitemapUrl("/", Early)),
            new FakeSource(new SitemapUrl("/about/", Late), new SitemapUrl("/legal/privacy/", Early)),
        ]);

        var urls = await ReadFileAsync(provider, "static-1.xml");

        Assert.Equal(["/", "/about/", "/legal/privacy/"], urls.Select(url => url.Path));
        Assert.Equal(Late, urls.Single(url => url.Path == "/about/").LastModifiedUtc);
    }

    [Fact]
    public async Task A_path_with_an_index_state_row_is_removed()
    {
        var provider = CreateProvider(
            [new FakeSource(new SitemapUrl("/", Early), new SitemapUrl("/cs2/items/ak-47-redline/", Late))],
            new FakePageIndexStateQuery("/cs2/items/ak-47-redline/"));

        var urls = await ReadFileAsync(provider, "static-1.xml");

        Assert.Equal(["/"], urls.Select(url => url.Path));
    }

    [Fact]
    public async Task The_list_is_split_at_the_limit_into_numbered_files()
    {
        var provider = CreateProvider(
            [new FakeSource(new SitemapUrl("/c/", Early), new SitemapUrl("/a/", Early), new SitemapUrl("/b/", Late))],
            maximumUrlsPerFile: 2);

        var files = await provider.GetFilesAsync(CancellationToken.None);

        Assert.Equal(["static-1.xml", "static-2.xml"], files.Select(file => file.FileName));
        Assert.Equal(Late, files[0].LastModifiedUtc);
        Assert.Equal(Early, files[1].LastModifiedUtc);
        Assert.Equal(["/a/", "/b/"], (await ReadFileAsync(provider, "static-1.xml")).Select(url => url.Path));
        Assert.Equal(["/c/"], (await ReadFileAsync(provider, "static-2.xml")).Select(url => url.Path));
    }

    [Fact]
    public async Task No_sources_gives_no_files()
    {
        var provider = CreateProvider([]);

        Assert.Empty(await provider.GetFilesAsync(CancellationToken.None));
        Assert.Empty(await ReadFileAsync(provider, "static-1.xml"));
    }

    [Theory]
    [InlineData("static-2.xml")]
    [InlineData("static-0.xml")]
    [InlineData("static-x.xml")]
    [InlineData("cs2-items-cohort-01-1.xml")]
    public async Task An_unknown_or_malformed_file_name_gives_no_urls(string fileName)
    {
        var provider = CreateProvider([new FakeSource(new SitemapUrl("/", Early))]);

        Assert.Empty(await ReadFileAsync(provider, fileName));
    }

    [Fact]
    public void The_section_name_is_static()
    {
        Assert.Equal("static", CreateProvider([]).SectionName);
    }
}
