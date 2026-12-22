using System.Net;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.IndexNow;
using VirtualEconomyIndex.Web.Seo.LaunchChecklist;
using VirtualEconomyIndex.Web.Seo.LaunchChecklist.Checks;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Robots;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;
using static VirtualEconomyIndex.Web.Tests.Seo.LaunchChecklist.StubOriginHandler;

namespace VirtualEconomyIndex.Web.Tests.Seo.LaunchChecklist;

/// <summary>Each check against a stub origin: a passing and a failing answer.</summary>
public sealed class LaunchChecksTests
{
    private const string Key = "0123456789abcdef0123456789abcdef";

    private static readonly Uri OriginAddress = new(Origin);

    private static readonly IOptions<SeoOptions> Seo = Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" });

    private static readonly IAbsoluteUrlBuilder UrlBuilder = new AbsoluteUrlBuilder(Seo);

    [Theory]
    [InlineData(HttpStatusCode.MovedPermanently, LaunchCheckOutcome.Pass)]
    [InlineData(HttpStatusCode.Found, LaunchCheckOutcome.Fail)]
    public async Task Host_redirect(HttpStatusCode status, LaunchCheckOutcome expected)
    {
        using var client = Client(request => request.RequestUri!.AbsoluteUri == Origin
            ? Respond(HttpStatusCode.OK)
            : Respond(status, headers: ("Location", Origin)));

        await AssertOutcomeAsync(new HostRedirectCheck(), client, expected);
    }

    [Fact]
    public async Task Host_redirect_is_skipped_for_a_loopback_origin_without_a_request()
    {
        using var handler = new StubOriginHandler(_ => null);
        using var client = new HttpClient(handler);

        var result = await new HostRedirectCheck().RunAsync(client, new Uri("http://localhost/"), CancellationToken.None);

        Assert.Equal(LaunchCheckOutcome.Manual, result.LaunchCheckOutcome);
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("/cs2/", LaunchCheckOutcome.Pass)]
    [InlineData("/Cs2/", LaunchCheckOutcome.Fail)]
    public async Task Normalisation(string location, LaunchCheckOutcome expected)
    {
        using var client = Client(request => request.RequestUri!.AbsolutePath switch
        {
            "/CS2" => Respond(HttpStatusCode.MovedPermanently, headers: ("Location", location)),
            "/cs2/" => Respond(HttpStatusCode.OK),
            _ => null,
        });

        await AssertOutcomeAsync(new NormalisationCheck(), client, expected);
    }

    [Theory]
    [InlineData("", LaunchCheckOutcome.Pass)]
    [InlineData("Disallow: /\n", LaunchCheckOutcome.Fail)]
    public async Task Robots_file(string appended, LaunchCheckOutcome expected)
    {
        var writer = new RobotsFileWriter(Options.Create(new RobotsOptions()), Seo, UrlBuilder);
        using var client = Client(_ => Respond(HttpStatusCode.OK, writer.Write() + appended));

        await AssertOutcomeAsync(new RobotsFileCheck(writer, UrlBuilder), client, expected);
    }

    [Theory]
    [InlineData("/a/", "index, follow", LaunchCheckOutcome.Pass)]
    [InlineData("/b/", "index, follow", LaunchCheckOutcome.Fail)]
    [InlineData("/a/", "noindex, follow", LaunchCheckOutcome.Fail)]
    public async Task Sitemap(string canonicalPath, string robots, LaunchCheckOutcome expected)
    {
        var html = $"<link rel=\"canonical\" href=\"{Origin.TrimEnd('/')}{canonicalPath}\"><meta name=\"robots\" content=\"{robots}\">";
        using var client = Client(request => SitemapOr(request, ["/a/"], _ => Respond(HttpStatusCode.OK, html)));

        await AssertOutcomeAsync(new SitemapCheck(Options.Create(new LaunchChecklistOptions())), client, expected);
    }

    [Fact]
    public async Task Sitemap_samples_at_most_the_configured_number_of_urls_of_a_file()
    {
        var paths = Enumerable.Range(0, 120).Select(number => $"/page-{number}/").ToArray();
        using var handler = new StubOriginHandler(request => SitemapOr(request, paths, page => Respond(
            HttpStatusCode.OK,
            $"<link rel=\"canonical\" href=\"{page.RequestUri}\"><meta name=\"robots\" content=\"index, follow\">")));
        using var client = new HttpClient(handler);

        await AssertOutcomeAsync(new SitemapCheck(Options.Create(new LaunchChecklistOptions())), client, LaunchCheckOutcome.Pass);

        Assert.Equal(50, handler.Requests.Count(request => request.RequestUri!.AbsolutePath.StartsWith("/page-", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData(Key, IndexNowOutcome.Accepted, LaunchCheckOutcome.Pass)]
    [InlineData("another", IndexNowOutcome.Accepted, LaunchCheckOutcome.Fail)]
    [InlineData(Key, IndexNowOutcome.KeyRejected, LaunchCheckOutcome.Fail)]
    public async Task Index_now_key(string body, IndexNowOutcome submission, LaunchCheckOutcome expected)
    {
        using var client = Client(request => request.RequestUri!.AbsolutePath == $"/{Key}.txt" ? Respond(HttpStatusCode.OK, body) : null);
        var indexNow = new FakeIndexNowClient(submission);
        var check = new IndexNowKeyCheck(
            new FixedOptionsMonitor<IndexNowOptions>(new IndexNowOptions { Enabled = true, Key = Key }),
            indexNow,
            new LaunchCheckRunSettings { SubmitIndexNow = true });

        await AssertOutcomeAsync(check, client, expected);
        Assert.Equal(["/"], indexNow.Submitted);
    }

    [Fact]
    public async Task Index_now_key_is_manual_without_a_configured_key()
    {
        using var client = Client(_ => null);
        var check = new IndexNowKeyCheck(
            new FixedOptionsMonitor<IndexNowOptions>(new IndexNowOptions()),
            new FakeIndexNowClient(IndexNowOutcome.Accepted),
            new LaunchCheckRunSettings());

        await AssertOutcomeAsync(check, client, LaunchCheckOutcome.Manual);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotModified, LaunchCheckOutcome.Pass)]
    [InlineData(HttpStatusCode.OK, LaunchCheckOutcome.Fail)]
    public async Task Conditional_request(HttpStatusCode second, LaunchCheckOutcome expected)
    {
        using var client = Client(request => request.Headers.IfNoneMatch.Count > 0
            ? Respond(second)
            : Respond(HttpStatusCode.OK, headers: ("ETag", "\"abc\"")));

        await AssertOutcomeAsync(new ConditionalRequestCheck(), client, expected);
    }

    [Theory]
    [InlineData(false, "private, no-store", LaunchCheckOutcome.Pass)]
    [InlineData(true, "private, no-store", LaunchCheckOutcome.Fail)]
    [InlineData(false, "public, max-age=60", LaunchCheckOutcome.Fail)]
    public async Task Cache_and_cookie(bool setsCookieForACookie, string searchCaching, LaunchCheckOutcome expected)
    {
        using var client = Client(request => SitemapOr(request, ["/cs2/items/ak-47-redline/"], page =>
        {
            if (page.RequestUri!.AbsolutePath == "/search/")
            {
                return Respond(HttpStatusCode.OK, headers: ("Cache-Control", searchCaching));
            }

            var response = Respond(HttpStatusCode.OK, headers: ("Cache-Control", "public, max-age=60"));
            if (setsCookieForACookie && page.Headers.Contains("Cookie"))
            {
                response.Headers.TryAddWithoutValidation("Set-Cookie", "a=b");
            }

            return response;
        }));

        await AssertOutcomeAsync(new CacheAndCookieCheck(), client, expected);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, LaunchCheckOutcome.Pass)]
    [InlineData(HttpStatusCode.OK, LaunchCheckOutcome.Fail)]
    public async Task Not_found(HttpStatusCode status, LaunchCheckOutcome expected)
    {
        using var client = Client(_ => Respond(status));

        await AssertOutcomeAsync(new NotFoundCheck(), client, expected);
    }

    [Theory]
    [InlineData("WebSite", LaunchCheckOutcome.Pass)]
    [InlineData("WebPage", LaunchCheckOutcome.Fail)]
    public async Task Home_structured_data(string secondType, LaunchCheckOutcome expected)
    {
        var identifiers = new StructuredDataIdentifiers(UrlBuilder);
        var html = "<script type=\"application/ld+json\">{\"@context\":\"https://schema.org\",\"@graph\":["
            + $"{{\"@type\":\"Organization\",\"@id\":\"{identifiers.Organization}\"}},"
            + $"{{\"@type\":\"{secondType}\",\"@id\":\"{identifiers.Website}\"}}]}}</script>";
        using var client = Client(_ => Respond(HttpStatusCode.OK, html));

        await AssertOutcomeAsync(new HomeStructuredDataCheck(identifiers), client, expected);
    }

    private static HttpResponseMessage? SitemapOr(
        HttpRequestMessage request, IReadOnlyList<string> paths, Func<HttpRequestMessage, HttpResponseMessage?> page)
    {
        const string Namespace = "http://www.sitemaps.org/schemas/sitemap/0.9";
        return request.RequestUri!.AbsolutePath switch
        {
            "/sitemap.xml" => Respond(HttpStatusCode.OK, $"<sitemapindex xmlns=\"{Namespace}\"><sitemap><loc>{Origin}sitemaps/a-1.xml</loc></sitemap></sitemapindex>"),
            "/sitemaps/a-1.xml" => Respond(
                HttpStatusCode.OK,
                $"<urlset xmlns=\"{Namespace}\">" + string.Concat(paths.Select(path => $"<url><loc>{Origin.TrimEnd('/')}{path}</loc></url>")) + "</urlset>"),
            _ => page(request),
        };
    }

    private static async Task AssertOutcomeAsync(ILaunchCheck check, HttpClient client, LaunchCheckOutcome expected)
    {
        var result = await check.RunAsync(client, OriginAddress, CancellationToken.None);

        Assert.True(expected == result.LaunchCheckOutcome, $"{result.Name}: {result.LaunchCheckOutcome} {result.Detail}");
        Assert.Equal(check.Name, result.Name);
    }

    private sealed class FakeIndexNowClient(IndexNowOutcome outcome) : IIndexNowClient
    {
        public List<string> Submitted { get; } = [];

        public Task<IndexNowResult> SubmitAsync(IReadOnlyCollection<string> paths, CancellationToken cancellationToken)
        {
            Submitted.AddRange(paths);
            return Task.FromResult(new IndexNowResult(paths.Count, 200, outcome));
        }
    }

    private sealed class FixedOptionsMonitor<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;

        public T Get(string? name) => value;

        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }
}
