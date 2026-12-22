using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.LinkGraphJob;

public sealed class LinkGraphCrawlerTests
{
    [Theory]
    [InlineData("/cs2/", "http://crawl.invalid:8080/cs2/")]
    [InlineData("//elsewhere.example/page/", "http://crawl.invalid:8080//elsewhere.example/page/")]
    [InlineData("/https://elsewhere.example/", "http://crawl.invalid:8080/https://elsewhere.example/")]
    public void EveryPathIsRequestedFromTheBaseAddress(string path, string expected)
    {
        var address = LinkGraphCrawler.BuildAddress("http://crawl.invalid:8080/ignored/", path);

        Assert.Equal("crawl.invalid", address.Host);
        Assert.Equal(expected, address.ToString());
    }

    [Fact]
    public void APathThatIsAnAddressIsRefused()
    {
        Assert.Throws<ArgumentException>(() => LinkGraphCrawler.BuildAddress("https://virtualeconomyindex.com", "https://elsewhere.example/"));
    }

    [Fact]
    public void ASitemapGivesThePathsOfThePublicHostOnly()
    {
        const string Xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">
              <url><loc>https://virtualeconomyindex.com/cs2/</loc><lastmod>2027-01-01T00:00:00Z</lastmod></url>
              <url><loc>https://elsewhere.example/page/</loc></url>
            </urlset>
            """;

        var (isIndex, paths) = LinkGraphCrawler.ParseSitemap(Xml, "virtualeconomyindex.com");

        Assert.False(isIndex);
        Assert.Equal(["/cs2/"], paths);
        Assert.True(LinkGraphCrawler.ParseSitemap("<sitemapindex><sitemap><loc>https://virtualeconomyindex.com/sitemaps/static-1.xml</loc></sitemap></sitemapindex>", "virtualeconomyindex.com").IsIndex);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, CrawlOutcome.Answered, true)]
    [InlineData(HttpStatusCode.NotFound, CrawlOutcome.Answered, false)]
    [InlineData(HttpStatusCode.MovedPermanently, CrawlOutcome.Answered, false)]
    [InlineData(HttpStatusCode.TooManyRequests, CrawlOutcome.Deferred, false)]
    [InlineData(HttpStatusCode.ServiceUnavailable, CrawlOutcome.Failed, false)]
    public async Task TheStatusDecidesTheOutcome(HttpStatusCode statusCode, CrawlOutcome expected, bool isAvailable)
    {
        using var handler = new StubSiteHandler(TimeProvider.System) { Pages = { ["/"] = "<p>home</p>" }, Statuses = { ["/"] = statusCode } };
        await using var provider = BuildProvider(handler);

        var response = await provider.GetRequiredService<LinkGraphCrawler>().GetAsync("/", null, CancellationToken.None);

        Assert.Equal(expected, response.Outcome);
        Assert.Equal(isAvailable, response.IsAvailable);
        Assert.Equal(["/"], handler.RequestedPaths);
        Assert.Equal([provider.GetRequiredService<LinkGraphCrawlerCredential>().Value], handler.CrawlerCredentials);
    }

    [Fact]
    public async Task ANetworkErrorIsAFailedRequest()
    {
        using var handler = new StubSiteHandler(TimeProvider.System) { NetworkErrorPaths = { "/" } };
        await using var provider = BuildProvider(handler);

        var response = await provider.GetRequiredService<LinkGraphCrawler>().GetAsync("/", null, CancellationToken.None);

        Assert.Equal(CrawlOutcome.Failed, response.Outcome);
    }

    [Fact]
    public void TheFragmentHoldsTheValuesOfTheTaskAndSchedulesTheJobDaily()
    {
        var configuration = LoadFragment();
        var schedule = JobScheduleReader.Read(configuration, "LinkGraphJob");
        var options = new LinkGraphJobOptions();
        configuration.GetSection(LinkGraphJobOptions.SectionName).Bind(options);

        Assert.True(schedule.Enabled);
        Assert.Equal(new TimeOnly(1, 30), schedule.DailyAtUtc);
        Assert.Null(schedule.IntervalSeconds);
        Assert.Equal("https://virtualeconomyindex.com", options.BaseAddress);
        Assert.Equal("virtualeconomyindex.com", options.PublicHost);
        Assert.Equal(10, options.RequestsPerSecond);
        Assert.Equal(5, options.MinimumInboundLinks);
        Assert.Equal(3, options.MaximumClickDepth);
        Assert.Equal(1, options.MaximumFailedRequestPercent);
    }

    [Fact]
    public void ASavedStateSurvivesTheRoundTripAndAnUnreadableOneStartsANewRun()
    {
        var state = new LinkGraphJobState { RunIdentifier = 42, Phase = LinkGraphPhase.Targets, LastPath = "/a/", CrawlSetSize = 9, FailedRequestCount = 1 };

        var read = LinkGraphJobState.Parse(state.Serialize());

        Assert.NotNull(read);
        Assert.Equal(state.Serialize(), read.Serialize());
        Assert.Null(LinkGraphJobState.Parse(null));
        Assert.Null(LinkGraphJobState.Parse("not json"));
    }

    internal static IConfigurationRoot LoadFragment() =>
        new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.LinkGraphJob.json"), optional: false)
            .Build();

    private static ServiceProvider BuildProvider(StubSiteHandler handler)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLinkGraphJob(LoadFragment());
        services.AddHttpClient(LinkGraphJobOptions.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => handler);
        return services.BuildServiceProvider();
    }
}
