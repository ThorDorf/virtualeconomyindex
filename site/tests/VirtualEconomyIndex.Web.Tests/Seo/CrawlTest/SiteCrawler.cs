using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Xml.Linq;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Queries.Site;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Sitemaps;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>
/// Crawls the Web host on the sample data set once, from the home page and every sitemap address through every
/// same-origin link. It is the class fixture of <see cref="DefinitionOfDoneCrawlTests"/>. The host runs with its clock at
/// the moment the sample data is anchored at, so prices never grow stale with the calendar.
/// </summary>
public sealed class SiteCrawler(DatabaseFixture fixture) : IAsyncLifetime
{
    public const int MaximumPageCount = 2000;

    private const string HomePath = "/";

    /// <summary>The per-visitor page limit, raised so that the crawl is never answered 429: far more than three requests per address.</summary>
    private const int PagePermitLimit = 100_000;

    private const string PagePermitLimitKey = "RateLimiting:Pages:PermitLimit";

    private static readonly string[] SkippedPrefixes = ["/account/", "/search/", "/go/", "/share/", "/embed/", "/style-guide/", "/cs2/surprise-me/"];

    private static readonly XNamespace Sitemap = SitemapXmlWriter.SitemapNamespace;

    private readonly HtmlParser parser = new();

    private readonly Dictionary<string, HashSet<string>> linkedFromPaths = new(StringComparer.Ordinal);

    private readonly Dictionary<string, List<string>> sitemapFiles = new(StringComparer.Ordinal);

    private readonly Queue<string> pending = new();

    private Uri publicOrigin = null!;

    private SiteCrawl? crawl;

    public SiteCrawl Crawl => crawl ?? throw new InvalidOperationException("The crawl has not run yet.");

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        using var hostingFactory = new HostingWebApplicationFactory(
            fixture.ConnectionString,
            new Dictionary<string, string?> { [PagePermitLimitKey] = PagePermitLimit.ToString(CultureInfo.InvariantCulture) });
        using var factory = hostingFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(DatabaseFixture.SampleNowUtc)))));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
        publicOrigin = new Uri(factory.Services.GetRequiredService<IOptions<SeoOptions>>().Value.PublicOrigin);

        var stopwatch = Stopwatch.StartNew();
        Enqueue(HomePath);
        await ReadSitemapsAsync(client);

        var visited = new List<CrawledPage>();
        while (visited.Count < MaximumPageCount && pending.TryDequeue(out var path))
        {
            visited.Add(await VisitAsync(client, factory.Services, path));
        }

        crawl = new SiteCrawl(
            visited.OrderBy(page => page.Path, StringComparer.Ordinal).ToList(),
            stopwatch.Elapsed,
            ReachedPageLimit: pending.Count > 0);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task ReadSitemapsAsync(HttpClient client)
    {
        var index = XDocument.Parse(await client.GetStringAsync(new Uri(SitemapEndpointModule.IndexPath, UriKind.Relative)));
        foreach (var filePath in Locations(index))
        {
            var file = XDocument.Parse(await client.GetStringAsync(new Uri(filePath, UriKind.Relative)));
            foreach (var path in Locations(file))
            {
                if (!sitemapFiles.TryGetValue(path, out var files))
                {
                    sitemapFiles[path] = files = [];
                }

                files.Add(filePath);
                Enqueue(path);
            }
        }
    }

    private IEnumerable<string> Locations(XDocument document)
    {
        foreach (var element in document.Descendants(Sitemap + "loc"))
        {
            var location = new Uri(element.Value, UriKind.Absolute);
            if (!HasSameOrigin(location, publicOrigin))
            {
                throw new InvalidOperationException($"The sitemap address {location} is not on {publicOrigin}.");
            }

            yield return location.PathAndQuery;
        }
    }

    private async Task<CrawledPage> VisitAsync(HttpClient client, IServiceProvider services, string path)
    {
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            throw new InvalidOperationException($"{path} answered 429: the crawl ran into the page rate limit, so its result means nothing.");
        }

        var headers = response.Headers.NonValidated.Concat(response.Content.Headers.NonValidated)
            .ToDictionary(header => header.Key, header => string.Join(", ", header.Value), StringComparer.OrdinalIgnoreCase);

        IHtmlDocument? document = null;
        if (response.StatusCode == HttpStatusCode.OK && response.Content.Headers.ContentType?.MediaType == "text/html")
        {
            document = parser.ParseDocument(await response.Content.ReadAsStringAsync());
            foreach (var link in SameOriginLinks(client, path, document))
            {
                Enqueue(link);
                linkedFromPaths[link].Add(path);
            }
        }

        var page = new CrawledPage(path, response.StatusCode, headers, document, linkedFromPaths[path])
        {
            StoredState = await ReadStoredStateAsync(services, path),
            SitemapFiles = sitemapFiles.TryGetValue(path, out var files) ? files : [],
            RepeatStatusCode = await RepeatAsync(client, path, document is null ? null : headers.GetValueOrDefault("ETag")),
        };

        return document is not null && page.Path == page.BarePath && PageTypeChecks.IsPagedList(page.PageType)
            ? page with { Pagination = await ProbePaginationAsync(client, path, document) }
            : page;
    }

    private static async Task<IndexState?> ReadStoredStateAsync(IServiceProvider services, string path)
    {
        await using var scope = services.CreateAsyncScope();
        var readModel = await scope.ServiceProvider.GetRequiredService<IPageIndexStateQuery>()
            .GetAsync(path.Split('?')[0], CancellationToken.None);
        return readModel?.State;
    }

    private static async Task<HttpStatusCode?> RepeatAsync(HttpClient client, string path, string? entityTag)
    {
        if (entityTag is null)
        {
            return null;
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(path, UriKind.Relative));
        request.Headers.TryAddWithoutValidation("If-None-Match", entityTag);
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }

    private static async Task<PaginationProbe> ProbePaginationAsync(HttpClient client, string path, IHtmlDocument document)
    {
        // The pagination always links the last page, so the highest linked number is the last page.
        var beyondLastPageNumber = 1 + document.QuerySelectorAll("a[href*='page=']")
            .Select(link => link.GetAttribute("href")!.Split("page=")[^1])
            .Select(text => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : 1)
            .Append(1)
            .Max();

        using var firstPage = await client.GetAsync(new Uri(path + "?page=1", UriKind.Relative));
        using var beyondLastPage = await client.GetAsync(
            new Uri(string.Create(CultureInfo.InvariantCulture, $"{path}?page={beyondLastPageNumber}"), UriKind.Relative));
        return new PaginationProbe(
            firstPage.StatusCode,
            firstPage.Headers.Location?.OriginalString,
            beyondLastPageNumber,
            beyondLastPage.StatusCode);
    }

    private IEnumerable<string> SameOriginLinks(HttpClient client, string path, IHtmlDocument document)
    {
        var pageAddress = new Uri(client.BaseAddress!, path);
        // Search engines leave a nofollow link alone too: the choices of a tool or a comparison are answers, not pages.
        return document.QuerySelectorAll("a[href]:not([rel~='nofollow'])")
            .Select(link => Uri.TryCreate(pageAddress, link.GetAttribute("href"), out var address) ? address : null)
            .OfType<Uri>()
            .Where(address => HasSameOrigin(address, pageAddress) || HasSameOrigin(address, publicOrigin))
            .Select(address => address.PathAndQuery)
            .Where(link => !SkippedPrefixes.Any(prefix => link.StartsWith(prefix, StringComparison.Ordinal)))
            .Distinct(StringComparer.Ordinal);
    }

    private static bool HasSameOrigin(Uri first, Uri second) =>
        Uri.Compare(first, second, UriComponents.SchemeAndServer, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0;

    private void Enqueue(string path)
    {
        if (linkedFromPaths.TryAdd(path, new HashSet<string>(StringComparer.Ordinal)))
        {
            pending.Enqueue(path);
        }
    }
}
