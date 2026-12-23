using System.Globalization;
using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.LinkGraphJob.LinkGraphJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.LinkGraphJob;

/// <summary>
/// ING-052 against MySQL 8.4 and a site in memory. The site has seven <c>page_index_states</c> rows and two pages without a row:
/// <code>
/// /          -> /a/ /b/ /about/ (and itself)        Indexable
/// /a/        -> /b/ /c/ /hidden/ /old/ /missing/    Indexable
/// /b/        -> /a/                                 Indexable
/// /c/        -> /d/                                 Indexable
/// /d/        -> /                                   Indexable
/// /no-index/ -> /c/ /d/                             NoIndex
/// /hidden/                                          Hidden
/// /about/    -> /no-index/ /a/                      no row, in the sitemap
/// /orphan/                                          no row, in the sitemap, linked from nowhere
/// </code>
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class LinkGraphJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string BaseAddress = "http://crawl.invalid:8080";

    private static readonly DateTime Now = new(2027, 1, 2, 1, 30, 0, DateTimeKind.Utc);

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(Now));

    private long nextStepIdentifier = 500;

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        await ExecuteAsync("DELETE FROM internal_links");
        await ExecuteAsync("DELETE FROM page_index_states");
        await ExecuteAsync("DELETE FROM link_graph_reports");
        await ExecuteAsync("DELETE FROM url_redirects");
        await InsertPagesAsync(
            (1, "/", "Indexable"),
            (2, "/a/", "Indexable"),
            (3, "/b/", "Indexable"),
            (4, "/c/", "Indexable"),
            (5, "/d/", "Indexable"),
            (6, "/no-index/", "NoIndex"),
            (7, "/hidden/", "Hidden"));
        await ExecuteAsync("INSERT INTO url_redirects (created_at_utc, from_path, to_path, status_code, reason) VALUES ('2027-01-01', '/old/', '/a/', 301, 'test')");
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task TheCountsAndDepthsMatchTheDrawnGraph()
    {
        using var handler = CreateSite();

        var result = await RunAsync(handler);

        Assert.Equal(8, result.ProcessedCount);
        Assert.Equal(
            ["/ 1 0", "/a/ 3 1", "/b/ 2 1", "/c/ 2 2", "/d/ 2 3", "/hidden/ 1 2", "/no-index/ 1 2"],
            await ColumnAsync("SELECT CONCAT(url_path, ' ', inbound_link_count, ' ', click_depth) FROM page_index_states ORDER BY url_path"));
        Assert.Equal(7, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE links_checked_at_utc = '2027-01-02 01:30:00'"));

        // Crawled, indexable, below 2 inbound links, deeper than 2, to hidden, to redirects, to missing, unlinked sitemap URLs.
        Assert.Equal("8 5 1 1 1 1 1 1 0", await ReportAsync("2027-01-02"));
        Assert.Equal(
            ["/a/ Available 2", "/b/ Available 3", "/c/ Available 4", "/hidden/ Hidden 7", "/missing/ NotFound -", "/old/ Redirect -"],
            await ColumnAsync("SELECT CONCAT(target_url_path, ' ', target_status, ' ', COALESCE(target_page_identifier, '-')) FROM internal_links WHERE source_page_identifier IN (2, 3) ORDER BY target_url_path"));
        Assert.Equal("Available", await StringAsync("SELECT target_status FROM internal_links WHERE target_url_path = '/about/'"));
        Assert.Equal(2, await ScalarAsync("SELECT link_count FROM internal_links WHERE source_page_identifier = 3 AND target_url_path = '/a/'"));
        Assert.Equal(14, await ScalarAsync("SELECT COUNT(*) FROM internal_links"));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM internal_link_candidates"));
    }

    [Fact]
    public async Task EveryRequestGoesToTheBaseAddressAndEachPathIsRequestedOnce()
    {
        using var handler = CreateSite();

        await RunAsync(handler);

        Assert.Equal([BaseAddress], handler.RequestedAuthorities);
        Assert.Equal([StubSiteHandler.PublicHost], handler.HostHeaders);
        Assert.Equal(["VirtualEconomyIndexLinkGraph/1.0"], handler.UserAgents);
        var pagePaths = handler.RequestedPaths.Where(path => !path.Contains("sitemap", StringComparison.Ordinal)).ToList();
        Assert.Equal(pagePaths.Distinct().Order(StringComparer.Ordinal), pagePaths.Order(StringComparer.Ordinal));
        Assert.DoesNotContain("/hidden/", pagePaths);
        Assert.DoesNotContain("/old/", pagePaths);
        Assert.Contains("/missing/", pagePaths);
    }

    [Fact]
    public async Task ACrawlOverManyStepsShowsNothingUntilItIsDoneAndGivesTheSameGraph()
    {
        using (var oneStepHandler = CreateSite())
        {
            await RunAsync(oneStepHandler);
        }

        var expectedLinks = await GraphAsync();
        var expectedReport = await ReportAsync("2027-01-02");
        await ExecuteAsync("DELETE FROM link_graph_reports");
        await ExecuteAsync("DELETE FROM internal_links");
        await ExecuteAsync("INSERT INTO internal_links (source_page_identifier, target_url_path, target_page_identifier, target_status, link_count) VALUES (1, '/previous/', NULL, 'NotFound', 1)");
        await ExecuteAsync("INSERT INTO internal_link_candidates (job_run_identifier, source_page_identifier, target_url_path, target_page_identifier, target_status, link_count) VALUES (1, 1, '/left-over/', NULL, 'NotFound', 1)");
        using var handler = CreateSite();
        handler.TimePerRequest = TimeSpan.FromSeconds(1);

        var steps = 0;
        JobStepResult result;
        string? savedState = null;
        do
        {
            if (savedState?.Contains("\"Links\"", StringComparison.Ordinal) != true && savedState?.Contains("\"Cleanup\"", StringComparison.Ordinal) != true)
            {
                Assert.Equal(["1 /previous/"], await ColumnAsync("SELECT CONCAT(source_page_identifier, ' ', target_url_path) FROM internal_links"));
                Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM link_graph_reports"));
            }

            result = await RunStepAsync(handler, savedState, budgetSeconds: 5);
            savedState = result.SavedState;
            steps++;
            Assert.True(steps < 50, result.Summary);
        }
        while (!result.IsComplete);

        Assert.True(steps > 3);
        Assert.Equal(expectedLinks, await GraphAsync());
        Assert.Equal(expectedReport, await ReportAsync("2027-01-02"));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM internal_link_candidates"));
    }

    [Fact]
    public async Task ARepeatedStepAfterARecycleGivesTheSameGraph()
    {
        using var handler = CreateSite();
        handler.TimePerRequest = TimeSpan.FromSeconds(1);
        var first = await RunStepAsync(handler, null, budgetSeconds: 6);
        await RunStepAsync(handler, first.SavedState, budgetSeconds: 6);
        handler.TimePerRequest = TimeSpan.Zero;

        await RunAsync(handler, first.SavedState);

        Assert.Equal("8 5 1 1 1 1 1 1 0", await ReportAsync("2027-01-02"));
        Assert.Equal(14, await ScalarAsync("SELECT COUNT(*) FROM internal_links"));
    }

    [Fact]
    public async Task AFailureWhilePublishingLeavesThePreviousGraphAndTheNextStepPublishes()
    {
        await ExecuteAsync("INSERT INTO internal_links (source_page_identifier, target_url_path, target_page_identifier, target_status, link_count) VALUES (1, '/previous/', NULL, 'NotFound', 1)");
        using var handler = CreateSite();
        var crawled = await RunStepAsync(handler, null);
        var candidateCount = await ScalarAsync("SELECT COUNT(*) FROM internal_link_candidates");
        var pagesBefore = await ChecksumAsync("page_index_states");

        // The report is the last statement of the transaction: everything before it has to be undone.
        await ExecuteAsync("ALTER TABLE link_graph_reports RENAME TO link_graph_reports_moved");
        try
        {
            await Assert.ThrowsAsync<MySqlConnector.MySqlException>(() => RunStepAsync(handler, crawled.SavedState));
        }
        finally
        {
            await ExecuteAsync("ALTER TABLE link_graph_reports_moved RENAME TO link_graph_reports");
        }

        Assert.Equal(["1 /previous/"], await ColumnAsync("SELECT CONCAT(source_page_identifier, ' ', target_url_path) FROM internal_links"));
        Assert.Equal(pagesBefore, await ChecksumAsync("page_index_states"));
        Assert.Equal(candidateCount, await ScalarAsync("SELECT COUNT(*) FROM internal_link_candidates"));

        await RunAsync(handler, crawled.SavedState);
        Assert.Equal(14, await ScalarAsync("SELECT COUNT(*) FROM internal_links"));
    }

    [Fact]
    public async Task TheLinksFollowInBatchesAndARepeatedStepLosesNone()
    {
        using var handler = CreateSite();
        var crawled = await RunStepAsync(handler, null);
        var published = await RunStepAsync(handler, crawled.SavedState);
        Assert.Equal("8 5 1 1 1 1 1 1 0", await ReportAsync("2027-01-02"));

        // A step copies one batch of three pages. Its result is dropped, as when the process stops.
        var firstBatch = await RunStepAsync(handler, published.SavedState);
        Assert.Equal(3, await ScalarAsync("SELECT COUNT(DISTINCT source_page_identifier) FROM internal_links"));
        await RunStepAsync(handler, firstBatch.SavedState);

        await RunAsync(handler, published.SavedState);

        Assert.Equal(14, await ScalarAsync("SELECT COUNT(*) FROM internal_links"));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM internal_link_candidates"));
    }

    [Fact]
    public async Task ATargetThatIsOnlyLinkedIsAvailableWhenItAnswers()
    {
        using var handler = CreateSite();
        handler.Pages["/a/"] = "<a href='/b/'>b</a><a href='/c/'>c</a><a href='/unlisted/'>u</a><a href='/missing/'>m</a>";
        handler.Pages["/unlisted/"] = "<p>not in the sitemap</p>";

        var result = await RunAsync(handler);

        Assert.Equal(
            ["/missing/ NotFound", "/unlisted/ Available"],
            await ColumnAsync("SELECT CONCAT(target_url_path, ' ', target_status) FROM internal_links WHERE target_url_path IN ('/missing/', '/unlisted/') ORDER BY target_url_path"));
        Assert.Contains("missing pages 1;", result.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TwoPercentFailuresKeepTheOldGraphAndOnePercentDoesNot()
    {
        await ExecuteAsync("DELETE FROM page_index_states");
        var pages = Enumerable.Range(1, 100).Select(number => (number, number == 1 ? "/" : $"/page-{number}/", "Indexable")).ToArray();
        await InsertPagesAsync(pages);
        await ExecuteAsync("INSERT INTO internal_links (source_page_identifier, target_url_path, target_page_identifier, target_status, link_count) VALUES (1, '/previous/', NULL, 'NotFound', 1)");
        using var handler = new StubSiteHandler(clock);
        foreach (var (_, path, _) in pages)
        {
            handler.Pages[path] = "<a href='/'>home</a>";
        }

        handler.Statuses["/page-50/"] = HttpStatusCode.InternalServerError;
        handler.NetworkErrorPaths.Add("/page-60/");
        await Assert.ThrowsAsync<InvalidOperationException>(() => RunAsync(handler));
        Assert.Equal(["1 /previous/"], await ColumnAsync("SELECT CONCAT(source_page_identifier, ' ', target_url_path) FROM internal_links"));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM link_graph_reports"));

        handler.NetworkErrorPaths.Clear();
        var result = await RunAsync(handler);
        Assert.Equal(1, result.FailedCount);
        Assert.Equal(98, await ScalarAsync("SELECT inbound_link_count FROM page_index_states WHERE url_path = '/'"));
    }

    [Fact]
    public async Task ARateLimitedPageIsNotAFailureAndIsAskedAgainInTheNextStep()
    {
        using var handler = CreateSite();
        handler.RateLimitedOnce.Add("/c/");

        var first = await RunStepAsync(handler, null);

        Assert.False(first.IsComplete);
        Assert.Equal(0, first.FailedCount);
        Assert.Equal(3, first.ProcessedCount);
        await RunAsync(handler, first.SavedState);
        Assert.Equal("8 5 1 1 1 1 1 1 0", await ReportAsync("2027-01-02"));
    }

    [Fact]
    public async Task AnUnreadableSitemapKeepsTheOldGraph()
    {
        using var handler = CreateSite();
        handler.Statuses["/sitemaps/static-1.xml"] = HttpStatusCode.InternalServerError;

        await Assert.ThrowsAsync<InvalidOperationException>(() => RunAsync(handler));

        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM link_graph_reports"));
    }

    [Fact]
    public async Task ASecondRunChangesNoRowAndALaterRunOnTheSameDayReplacesTheReport()
    {
        using var handler = CreateSite();
        await RunAsync(handler);
        var checksums = await ChecksumsAsync();

        await RunAsync(handler);
        Assert.Equal(checksums, await ChecksumsAsync());

        handler.Pages["/a/"] = "<a href='/b/'>b</a><a href='/c/'>c</a>";
        clock.Advance(TimeSpan.FromHours(3));
        await RunAsync(handler);
        Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM link_graph_reports"));
        Assert.Equal("8 5 1 1 0 0 0 1 0", await ReportAsync("2027-01-02"));
    }

    private StubSiteHandler CreateSite()
    {
        var handler = new StubSiteHandler(clock);
        handler.Pages["/"] = "<a href='#main'>skip</a><a href='/a/'>a</a><a href='/b/'>b</a><a href='/about/'>about</a>";
        handler.Pages["/a/"] = "<a href='/b/'>b</a><a href='/c/'>c</a><a href='/hidden/'>h</a><a href='/old/'>o</a><a href='/missing/'>m</a><a href='/go/skinport/'>g</a><a href='https://elsewhere.example/'>e</a>";
        handler.Pages["/b/"] = "<a href='/a/'>a</a><a href='/a/?sort=price'>a</a>";
        handler.Pages["/c/"] = "<a href='/d/'>d</a>";
        handler.Pages["/d/"] = $"<a href='https://{StubSiteHandler.PublicHost}/'>home</a>";
        handler.Pages["/no-index/"] = "<a href='/c/'>c</a><a href='/d/'>d</a>";
        handler.Pages["/about/"] = "<a href='/no-index/'>n</a><a href='/a/'>a</a>";
        handler.Pages["/orphan/"] = "<a href='#main'>skip</a>";
        handler.SitemapPaths.AddRange(["/", "/a/", "/b/", "/c/", "/d/", "/about/", "/orphan/"]);
        return handler;
    }

    /// <summary>Runs steps until the run is complete. Each has its own step identifier, as the job runner gives it.</summary>
    private async Task<JobStepResult> RunAsync(StubSiteHandler handler, string? savedState = null)
    {
        var result = await RunStepAsync(handler, savedState);
        for (var step = 0; !result.IsComplete && step < 60; step++)
        {
            result = await RunStepAsync(handler, result.SavedState);
        }

        Assert.True(result.IsComplete, result.Summary);
        return result;
    }

    private async Task<JobStepResult> RunStepAsync(StubSiteHandler handler, string? savedState, int budgetSeconds = 45)
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddConfiguration(LinkGraphCrawlerTests.LoadFragment())
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["LinkGraph:BaseAddress"] = BaseAddress,
                ["LinkGraph:RequestsPerSecond"] = "1000",
                ["LinkGraph:MinimumInboundLinks"] = "2",
                ["LinkGraph:MaximumClickDepth"] = "2",
                ["LinkGraph:CrawlBatchSize"] = "2",
                ["LinkGraph:WriteBatchSize"] = "3",
                ["LinkGraph:MaximumFailedRequestPercent"] = "1",
            })
            .Build();
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddLinkGraphJob(configuration);
            services.AddHttpClient(LinkGraphJobOptions.HttpClientName)
                .ConfigurePrimaryHttpMessageHandler(() => new KeepAliveHandler(handler));
        });
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().OfType<Job>().Single();
        var now = clock.GetUtcNow().UtcDateTime;
        return await job.RunStepAsync(new JobStepContext(nextStepIdentifier++, now, now.AddSeconds(budgetSeconds), Now, null, savedState), CancellationToken.None);
    }

    private async Task InsertPagesAsync(params (int Identifier, string Path, string State)[] pages)
    {
        var values = string.Join(", ", pages.Select(page =>
            string.Create(CultureInfo.InvariantCulture, $"({page.Identifier}, '2027-01-01', 'Item', '{page.Path}', '{page.State}', 1, 0, '2027-01-01')")));
        await ExecuteAsync("INSERT INTO page_index_states (identifier, created_at_utc, page_type, url_path, state, passes_data_quality, release_priority, content_changed_at_utc) VALUES " + values);
    }

    private async Task<string> GraphAsync() =>
        string.Join('\n', await ColumnAsync("SELECT CONCAT_WS(' ', source_page_identifier, target_url_path, COALESCE(target_page_identifier, '-'), target_status, link_count) FROM internal_links ORDER BY source_page_identifier, target_url_path"));

    private async Task<string?> ReportAsync(string reportDate) =>
        await StringAsync(
            "SELECT CONCAT_WS(' ', crawled_page_count, indexable_page_count, pages_below_minimum_inbound_links_count, pages_beyond_maximum_click_depth_count, "
            + "links_to_hidden_pages_count, links_to_redirects_count, links_to_missing_pages_count, unlinked_sitemap_url_count, passes_check) "
            + $"FROM link_graph_reports WHERE report_date = '{reportDate}'");

    private async Task<string> ChecksumsAsync() =>
        string.Join(' ', await ChecksumAsync("internal_links"), await ChecksumAsync("page_index_states"), await ChecksumAsync("link_graph_reports"), await ChecksumAsync("internal_link_candidates"));

    private async Task<long> ChecksumAsync(string tableName) => (await RowsAsync($"CHECKSUM TABLE {tableName}", reader => reader.GetInt64(1))).Single();

    private Task<List<string>> ColumnAsync(string statement) => RowsAsync(statement, reader => reader.GetString(0));

    private async Task ExecuteAsync(string statement) => await ScalarObjectAsync(statement);

    private async Task<long> ScalarAsync(string statement) =>
        Convert.ToInt64(await ScalarObjectAsync(statement), CultureInfo.InvariantCulture);

    private async Task<string?> StringAsync(string statement) =>
        Convert.ToString(await ScalarObjectAsync(statement), CultureInfo.InvariantCulture);

    private async Task<object?> ScalarObjectAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        return await command.ExecuteScalarAsync();
    }

    private async Task<List<T>> RowsAsync<T>(string statement, Func<MySqlConnector.MySqlDataReader, T> read)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        var rows = new List<T>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            rows.Add(read(reader));
        }

        return rows;
    }

    /// <summary>The client factory disposes its handlers with the provider of one step; the site outlives it.</summary>
    private sealed class KeepAliveHandler(StubSiteHandler site) : HttpMessageHandler
    {
        private readonly HttpMessageInvoker invoker = new(site, disposeHandler: false);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            invoker.SendAsync(request, cancellationToken);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                invoker.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
