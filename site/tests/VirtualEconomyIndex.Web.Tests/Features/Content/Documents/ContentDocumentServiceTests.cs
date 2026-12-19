using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Caching.Policies;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Documents;

public sealed class ContentDocumentServiceTests : IDisposable
{
    private const string UrlPath = "/learn/how-prices-work/";
    private const string SourcePath = "content/articles/how-prices-work.md";

    private readonly TemporaryContentRoot root = new();
    private readonly FakeContentPageQuery pageQuery = new();
    private readonly FakeContentListQuery listQuery = new();
    private readonly CountingContentBodyBuilder bodyBuilder = new();
    private readonly ServiceProvider cacheProvider;

    public ContentDocumentServiceTests()
    {
        cacheProvider = new ServiceCollection().AddHybridCache().Services.BuildServiceProvider();
    }

    public void Dispose()
    {
        cacheProvider.Dispose();
        root.Dispose();
    }

    [Fact]
    public async Task A_published_file_is_returned_with_its_front_matter_body_and_modified_time()
    {
        root.Write("articles/how-prices-work.md", File("published", updated: "2026-02-03"));
        pageQuery.Add(UrlPath, SourcePath, gameSlug: "cs2");

        var document = await CreateService().GetByUrlPathAsync(UrlPath, CancellationToken.None);

        Assert.NotNull(document);
        Assert.Equal("How prices work", document.FrontMatter.Title);
        Assert.Equal(ContentStatus.Published, document.FrontMatter.Status);
        Assert.Equal(UrlPath, document.UrlPath);
        Assert.Equal(new DateTime(2026, 2, 3, 0, 0, 0, DateTimeKind.Utc), document.ModifiedAtUtc);
        Assert.Equal(DateTimeKind.Utc, document.ModifiedAtUtc.Kind);
        Assert.Single(document.Body.Segments);
        Assert.Equal(UrlPath, bodyBuilder.LastContext!.UrlPath);
        Assert.Equal("cs2", bodyBuilder.LastContext.GameSlug);
    }

    [Fact]
    public async Task Without_an_updated_date_the_modified_time_is_the_published_date()
    {
        root.Write("articles/how-prices-work.md", File("published", updated: null));
        pageQuery.Add(UrlPath, SourcePath);

        var document = await CreateService().GetByUrlPathAsync(UrlPath, CancellationToken.None);

        Assert.Equal(new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc), document!.ModifiedAtUtc);
    }

    [Fact]
    public async Task A_draft_is_not_returned_while_show_drafts_is_false()
    {
        root.Write("articles/how-prices-work.md", File("draft"));
        pageQuery.Add(UrlPath, SourcePath);

        var document = await CreateService(showDrafts: false).GetByUrlPathAsync(UrlPath, CancellationToken.None);

        Assert.Null(document);
    }

    [Fact]
    public async Task A_draft_is_returned_when_show_drafts_is_true()
    {
        root.Write("articles/how-prices-work.md", File("draft"));
        pageQuery.Add(UrlPath, SourcePath);

        var document = await CreateService(showDrafts: true).GetByUrlPathAsync(UrlPath, CancellationToken.None);

        Assert.NotNull(document);
        Assert.Equal(ContentStatus.Draft, document.FrontMatter.Status);
    }

    [Fact]
    public async Task A_cached_draft_is_still_not_returned_to_a_service_that_does_not_show_drafts()
    {
        root.Write("articles/how-prices-work.md", File("draft"));
        pageQuery.Add(UrlPath, SourcePath);
        Assert.NotNull(await CreateService(showDrafts: true).GetByUrlPathAsync(UrlPath, CancellationToken.None));

        var document = await CreateService(showDrafts: false).GetByUrlPathAsync(UrlPath, CancellationToken.None);

        Assert.Null(document);
    }

    [Fact]
    public async Task A_path_without_a_row_returns_null()
    {
        root.Write("articles/how-prices-work.md", File("published"));

        var document = await CreateService().GetByUrlPathAsync(UrlPath, CancellationToken.None);

        Assert.Null(document);
        Assert.Equal(0, bodyBuilder.CallCount);
    }

    [Theory]
    [InlineData("content/../secret.md")]
    [InlineData("content/articles/../../secret.md")]
    [InlineData("../secret.md")]
    [InlineData("/etc/secret.md")]
    [InlineData("content/./secret.md")]
    [InlineData("content\\..\\secret.md")]
    [InlineData("content/")]
    public async Task A_source_path_outside_the_content_folder_returns_null(string sourcePath)
    {
        System.IO.File.WriteAllText(Path.Combine(root.ApplicationDirectory, "secret.md"), File("published"));
        root.Write("secret.md", File("published"));
        pageQuery.Add(UrlPath, sourcePath);

        var document = await CreateService().GetByUrlPathAsync(UrlPath, CancellationToken.None);

        Assert.Null(document);
        Assert.Equal(0, bodyBuilder.CallCount);
    }

    [Fact]
    public async Task A_missing_file_returns_null()
    {
        pageQuery.Add(UrlPath, SourcePath);

        var document = await CreateService().GetByUrlPathAsync(UrlPath, CancellationToken.None);

        Assert.Null(document);
    }

    [Fact]
    public async Task A_file_that_cannot_be_parsed_returns_null()
    {
        root.Write("articles/how-prices-work.md", "No front matter here.\n");
        pageQuery.Add(UrlPath, SourcePath);

        var document = await CreateService().GetByUrlPathAsync(UrlPath, CancellationToken.None);

        Assert.Null(document);
    }

    [Fact]
    public async Task The_second_call_is_served_from_the_cache()
    {
        root.Write("articles/how-prices-work.md", File("published"));
        pageQuery.Add(UrlPath, SourcePath);

        var first = await CreateService().GetByUrlPathAsync(UrlPath, CancellationToken.None);
        System.IO.File.Delete(Path.Combine(root.ContentDirectory, "articles", "how-prices-work.md"));
        var second = await CreateService().GetByUrlPathAsync(UrlPath, CancellationToken.None);

        Assert.NotNull(first);
        Assert.Same(first, second);
        Assert.Equal(1, bodyBuilder.CallCount);
    }

    [Fact]
    public async Task A_new_content_hash_reads_the_file_again()
    {
        root.Write("articles/how-prices-work.md", File("published"));
        pageQuery.Add(UrlPath, SourcePath, contentHash: "hash-1");
        var first = await CreateService().GetByUrlPathAsync(UrlPath, CancellationToken.None);

        root.Write("articles/how-prices-work.md", File("published", body: "Changed text."));
        pageQuery.Add(UrlPath, SourcePath, contentHash: "hash-2");
        var second = await CreateService().GetByUrlPathAsync(UrlPath, CancellationToken.None);

        Assert.NotSame(first, second);
        Assert.Equal(2, bodyBuilder.CallCount);
    }

    [Fact]
    public async Task The_content_tag_evicts_the_cached_document()
    {
        root.Write("articles/how-prices-work.md", File("published"));
        pageQuery.Add(UrlPath, SourcePath);
        await CreateService().GetByUrlPathAsync(UrlPath, CancellationToken.None);

        await cacheProvider.GetRequiredService<HybridCache>().RemoveByTagAsync("content");
        await CreateService().GetByUrlPathAsync(UrlPath, CancellationToken.None);

        Assert.Equal(2, bodyBuilder.CallCount);
    }

    [Fact]
    public async Task A_zero_editorial_duration_reads_the_file_every_time()
    {
        root.Write("articles/how-prices-work.md", File("published"));
        pageQuery.Add(UrlPath, SourcePath);

        await CreateService(editorialDurationSeconds: 0).GetByUrlPathAsync(UrlPath, CancellationToken.None);
        await CreateService(editorialDurationSeconds: 0).GetByUrlPathAsync(UrlPath, CancellationToken.None);

        Assert.Equal(2, bodyBuilder.CallCount);
    }

    [Fact]
    public async Task The_list_maps_the_query_entries_and_uses_the_configured_page_size()
    {
        listQuery.Entries.Add(new ContentListEntryReadModel(
            "Title", "Description", "/learn/a/", "thor", "cs2", new DateOnly(2026, 1, 2), new DateOnly(2026, 2, 3)));

        var list = await CreateService(listPageSize: 7).ListAsync(ContentType.Article, 3, CancellationToken.None);

        var summary = Assert.Single(list);
        Assert.Equal(new ContentSummary("Title", "Description", "/learn/a/", "thor", "cs2", new DateOnly(2026, 1, 2), new DateOnly(2026, 2, 3)), summary);
        var request = Assert.Single(listQuery.Requests);
        Assert.Equal(ContentType.Article, request.ContentType);
        Assert.Equal(3, request.Page.PageNumber);
        Assert.Equal(7, request.Page.PageSize);
    }

    private ContentDocumentService CreateService(bool showDrafts = false, int editorialDurationSeconds = 3600, int listPageSize = 50)
    {
        var cachingOptions = new CachingOptions();
        cachingOptions.Policies[OutputCachePolicyNames.Editorial] = new CachePolicyOptions { DurationSeconds = editorialDurationSeconds };

        return new ContentDocumentService(
            pageQuery,
            listQuery,
            new ContentFileParser(),
            bodyBuilder,
            cacheProvider.GetRequiredService<HybridCache>(),
            Options.Create(new ContentOptions { RootDirectory = "content", ShowDrafts = showDrafts, ListPageSize = listPageSize }),
            Options.Create(cachingOptions),
            new TestHostEnvironment(root.ApplicationDirectory, Environments.Production),
            NullLogger<ContentDocumentService>.Instance);
    }

    private static string File(string status, string? updated = "2026-02-03", string body = "Body text.") =>
        "---\n"
        + "title: \"How prices work\"\n"
        + "slug: how-prices-work\n"
        + "description: \"A description.\"\n"
        + "type: article\n"
        + $"status: {status}\n"
        + "author: thor\n"
        + "published: 2026-01-02\n"
        + (updated is null ? string.Empty : $"updated: {updated}\n")
        + "---\n"
        + body + "\n";
}
