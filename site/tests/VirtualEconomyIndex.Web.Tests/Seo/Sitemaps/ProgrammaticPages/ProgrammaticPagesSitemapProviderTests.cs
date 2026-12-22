using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Site;
using VirtualEconomyIndex.Web.Seo.Sitemaps;
using VirtualEconomyIndex.Web.Seo.Sitemaps.ProgrammaticPages;

namespace VirtualEconomyIndex.Web.Tests.Seo.Sitemaps.ProgrammaticPages;

public sealed class ProgrammaticPagesSitemapProviderTests
{
    private static readonly DateTime Early = new(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Late = new(2026, 12, 5, 9, 0, 0, DateTimeKind.Utc);

    private sealed class FakeSitemapFilesQuery(params SitemapFileReadModel[] files) : ISitemapFilesQuery
    {
        public Task<SitemapFilesReadModel> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new SitemapFilesReadModel(files));
    }

    private sealed class FakeSitemapUrlsQuery(Dictionary<string, SitemapUrlsReadModel> filesByName) : ISitemapUrlsQuery
    {
        public Task<SitemapUrlsReadModel?> GetAsync(string fileName, CancellationToken cancellationToken) =>
            Task.FromResult(filesByName.GetValueOrDefault(fileName));
    }

    private static ProgrammaticPagesSitemapProvider CreateProvider(SitemapFileReadModel[] files, params SitemapUrlsReadModel[] urlFiles) =>
        CreateProvider(null, files, urlFiles);

    private static ProgrammaticPagesSitemapProvider CreateProvider(SitemapOptions? options, SitemapFileReadModel[] files, params SitemapUrlsReadModel[] urlFiles) =>
        new(
            new FakeSitemapFilesQuery(files),
            new FakeSitemapUrlsQuery(urlFiles.ToDictionary(file => file.FileName, StringComparer.Ordinal)),
            Options.Create(options ?? new SitemapOptions()),
            NullLogger<ProgrammaticPagesSitemapProvider>.Instance);

    private static async Task<List<SitemapUrl>> ReadFileAsync(ProgrammaticPagesSitemapProvider provider, string fileName)
    {
        var urls = new List<SitemapUrl>();
        await foreach (var url in provider.GetUrlsAsync(fileName, CancellationToken.None))
        {
            urls.Add(url);
        }

        return urls;
    }

    [Fact]
    public void The_section_name_is_programmatic()
    {
        var provider = CreateProvider([]);

        Assert.Equal("programmatic", provider.SectionName);
    }

    [Fact]
    public async Task Files_map_to_sitemap_files_and_a_name_without_extension_gets_xml_appended()
    {
        var provider = CreateProvider(
            [new SitemapFileReadModel("cs2-items-cohort-01-1.xml", Late, 2), new SitemapFileReadModel("learn-1", Early, 1)]);

        var files = await provider.GetFilesAsync(CancellationToken.None);

        Assert.Equal(["cs2-items-cohort-01-1.xml", "learn-1.xml"], files.Select(file => file.FileName));
        Assert.Equal([Late, Early], files.Select(file => file.LastModifiedUtc));
    }

    [Fact]
    public async Task A_stored_name_without_extension_is_read_when_the_served_name_with_xml_is_requested()
    {
        var urlFile = new SitemapUrlsReadModel("learn-1", [new SitemapUrlReadModel("/learn/a/", Early), new SitemapUrlReadModel("/learn/b/", Late)]);
        var provider = CreateProvider([new SitemapFileReadModel("learn-1", Late, 2)], urlFile);

        var urls = await ReadFileAsync(provider, "learn-1.xml");

        Assert.Equal(["/learn/a/", "/learn/b/"], urls.Select(url => url.Path));
        Assert.Equal([Early, Late], urls.Select(url => url.LastModifiedUtc));
    }

    [Fact]
    public async Task A_path_with_a_query_string_or_without_a_trailing_slash_is_skipped()
    {
        var urlFile = new SitemapUrlsReadModel("learn-1.xml",
        [
            new SitemapUrlReadModel("/learn/a/", Early),
            new SitemapUrlReadModel("/learn/a/?page=2", Early),
            new SitemapUrlReadModel("/learn/b", Early),
            new SitemapUrlReadModel("/learn/c/", Late),
        ]);
        var provider = CreateProvider([new SitemapFileReadModel("learn-1.xml", Late, 4)], urlFile);

        var urls = await ReadFileAsync(provider, "learn-1.xml");

        Assert.Equal(["/learn/a/", "/learn/c/"], urls.Select(url => url.Path));
    }

    [Fact]
    public async Task An_unknown_file_yields_no_urls()
    {
        var provider = CreateProvider([new SitemapFileReadModel("learn-1.xml", Late, 1)]);

        var urls = await ReadFileAsync(provider, "missing-1.xml");

        Assert.Empty(urls);
    }

    [Fact]
    public async Task A_file_with_an_omitted_prefix_is_neither_listed_nor_served()
    {
        var urlFile = new SitemapUrlsReadModel("learn-1", [new SitemapUrlReadModel("/learn/a/", Early)]);
        var provider = CreateProvider(
            new SitemapOptions { OmittedFilePrefixes = ["learn-"] },
            [new SitemapFileReadModel("learn-1", Late, 1), new SitemapFileReadModel("static-1", Early, 1)],
            urlFile);

        var file = Assert.Single(await provider.GetFilesAsync(CancellationToken.None));

        Assert.Equal("static-1.xml", file.FileName);
        Assert.Empty(await ReadFileAsync(provider, "learn-1.xml"));
    }
}
