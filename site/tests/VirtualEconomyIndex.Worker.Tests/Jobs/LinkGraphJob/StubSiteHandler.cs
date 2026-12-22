using System.Net;
using System.Net.Http.Headers;
using System.Text;
using VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.LinkGraphJob;

/// <summary>A whole site in memory: pages by path, a sitemap index with one child file, and faults per path. Every other path is 404.</summary>
internal sealed class StubSiteHandler(TimeProvider timeProvider) : HttpMessageHandler
{
    public const string PublicHost = "virtualeconomyindex.com";

    public Dictionary<string, string> Pages { get; } = new(StringComparer.Ordinal);

    public List<string> SitemapPaths { get; } = [];

    /// <summary>Statuses that replace the normal answer for a path, until removed.</summary>
    public Dictionary<string, HttpStatusCode> Statuses { get; } = new(StringComparer.Ordinal);

    /// <summary>Paths that answer 429 once.</summary>
    public HashSet<string> RateLimitedOnce { get; } = new(StringComparer.Ordinal);

    public HashSet<string> NetworkErrorPaths { get; } = new(StringComparer.Ordinal);

    /// <summary>What a request costs on the fake clock.</summary>
    public TimeSpan TimePerRequest { get; set; } = TimeSpan.Zero;

    public List<string> RequestedPaths { get; } = [];

    public HashSet<string> RequestedAuthorities { get; } = [];

    public HashSet<string?> HostHeaders { get; } = [];

    public HashSet<string> UserAgents { get; } = [];

    public HashSet<string> CrawlerCredentials { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.PathAndQuery;
        RequestedPaths.Add(path);
        RequestedAuthorities.Add(request.RequestUri.GetLeftPart(UriPartial.Authority));
        HostHeaders.Add(request.Headers.Host);
        UserAgents.Add(request.Headers.UserAgent.ToString());
        CrawlerCredentials.UnionWith(request.Headers.GetValues(LinkGraphCrawlerCredential.HeaderName));
        if (TimePerRequest > TimeSpan.Zero)
        {
            ((Microsoft.Extensions.Time.Testing.FakeTimeProvider)timeProvider).Advance(TimePerRequest);
        }

        if (NetworkErrorPaths.Contains(path))
        {
            throw new HttpRequestException("connection refused");
        }

        if (RateLimitedOnce.Remove(path))
        {
            var rejection = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            rejection.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.Zero);
            return Task.FromResult(rejection);
        }

        if (Statuses.TryGetValue(path, out var status) && status != HttpStatusCode.OK)
        {
            return Task.FromResult(new HttpResponseMessage(status));
        }

        return Task.FromResult(path switch
        {
            "/sitemap.xml" => Answer($"<sitemapindex><sitemap><loc>https://{PublicHost}/sitemaps/static-1.xml</loc></sitemap></sitemapindex>", "application/xml"),
            "/sitemaps/static-1.xml" => Answer($"<urlset>{string.Concat(SitemapPaths.Select(sitemapPath => $"<url><loc>https://{PublicHost}{sitemapPath}</loc></url>"))}</urlset>", "application/xml"),
            _ => Pages.TryGetValue(path, out var html) ? Answer(html, "text/html") : new HttpResponseMessage(HttpStatusCode.NotFound),
        });
    }

    private static HttpResponseMessage Answer(string body, string mediaType) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, mediaType) };
}
