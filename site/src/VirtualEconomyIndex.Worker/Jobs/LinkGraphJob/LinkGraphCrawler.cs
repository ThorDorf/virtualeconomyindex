using System.Net;
using System.Net.Mime;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;

/// <summary>What one request of the crawl gave.</summary>
public enum CrawlOutcome
{
    /// <summary>The site answered; the status code says what.</summary>
    Answered,

    /// <summary>A network error, a timeout or a status 5xx.</summary>
    Failed,

    /// <summary>No answer about the page: the site's own rate limiter said 429, or the step ran out of time. Ask again later.</summary>
    Deferred,
}

/// <summary>The answer to one request. <paramref name="Body"/> is only read for status 200.</summary>
public sealed record CrawlResponse(CrawlOutcome Outcome, HttpStatusCode? StatusCode = null, string? Body = null, bool IsHtml = false, TimeSpan? RetryAfter = null)
{
    public bool IsAvailable => Outcome == CrawlOutcome.Answered && StatusCode == HttpStatusCode.OK;
}

/// <summary>
/// Requests pages of our own site. Every request goes to the scheme, host and port of <c>LinkGraph:BaseAddress</c>, whatever the path
/// looks like, with the <c>Host</c> header <c>LinkGraph:PublicHost</c>; redirects are not followed.
/// </summary>
public sealed class LinkGraphCrawler(
    IHttpClientFactory httpClientFactory,
    IOptions<LinkGraphJobOptions> options,
    LinkGraphCrawlerCredential credential,
    TimeProvider timeProvider)
{
    public const string UserAgent = "VirtualEconomyIndexLinkGraph/1.0";

    public const string SitemapIndexPath = "/sitemap.xml";

    /// <summary>
    /// Requests one path. When <paramref name="giveUpAtUtc"/> passes during the request, the outcome is
    /// <see cref="CrawlOutcome.Deferred"/>, so a slow page at the end of a step does not cost the step.
    /// </summary>
    public async Task<CrawlResponse> GetAsync(string path, DateTime? giveUpAtUtc, CancellationToken cancellationToken)
    {
        using var giveUpSource = new CancellationTokenSource(
            giveUpAtUtc is { } giveUpAt ? Positive(giveUpAt - timeProvider.GetUtcNow().UtcDateTime) : Timeout.InfiniteTimeSpan,
            timeProvider);
        using var requestSource = CancellationTokenSource.CreateLinkedTokenSource(giveUpSource.Token, cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Get, BuildAddress(options.Value.BaseAddress, path));
        request.Headers.Host = options.Value.PublicHost;
        request.Headers.UserAgent.ParseAdd(UserAgent);
        request.Headers.Add(LinkGraphCrawlerCredential.HeaderName, credential.Value);
        try
        {
            using var client = httpClientFactory.CreateClient(LinkGraphJobOptions.HttpClientName);
            using var response = await client.SendAsync(request, requestSource.Token).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                return new CrawlResponse(CrawlOutcome.Deferred, response.StatusCode, RetryAfter: response.Headers.RetryAfter?.Delta);
            }

            if ((int)response.StatusCode >= 500)
            {
                return new CrawlResponse(CrawlOutcome.Failed, response.StatusCode);
            }

            var body = response.StatusCode == HttpStatusCode.OK
                ? await response.Content.ReadAsStringAsync(requestSource.Token).ConfigureAwait(false)
                : null;
            var isHtml = string.Equals(response.Content.Headers.ContentType?.MediaType, MediaTypeNames.Text.Html, StringComparison.OrdinalIgnoreCase);
            return new CrawlResponse(CrawlOutcome.Answered, response.StatusCode, body, isHtml);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or OperationCanceledException
            && !cancellationToken.IsCancellationRequested)
        {
            return new CrawlResponse(giveUpSource.IsCancellationRequested ? CrawlOutcome.Deferred : CrawlOutcome.Failed);
        }
    }

    /// <summary>
    /// The paths of every URL of <c>/sitemap.xml</c> and its child files, or a <see cref="CrawlOutcome.Deferred"/> answer to try again
    /// later. Throws when a file cannot be read: without the sitemap the crawl set is not known.
    /// </summary>
    public async Task<SitemapPaths> ReadSitemapAsync(CancellationToken cancellationToken)
    {
        var paths = new SortedSet<string>(StringComparer.Ordinal);
        var files = new Queue<string>([SitemapIndexPath]);
        var requested = new HashSet<string>(StringComparer.Ordinal) { SitemapIndexPath };
        while (files.TryDequeue(out var file))
        {
            var response = await GetAsync(file, null, cancellationToken).ConfigureAwait(false);
            if (response.Outcome == CrawlOutcome.Deferred)
            {
                return new SitemapPaths(null, response);
            }

            if (!response.IsAvailable)
            {
                throw new InvalidOperationException($"The link graph crawl could not read {file} (status {response.StatusCode?.ToString() ?? "none"}).");
            }

            var (isIndex, locations) = ParseSitemap(response.Body!, options.Value.PublicHost);
            foreach (var location in locations)
            {
                if (!isIndex)
                {
                    paths.Add(location);
                }
                else if (requested.Add(location))
                {
                    files.Enqueue(location);
                }
            }
        }

        return new SitemapPaths(paths, null);
    }

    /// <summary>The paths of the <c>loc</c> elements on <paramref name="publicHost"/>, and whether the file is a sitemap index.</summary>
    internal static (bool IsIndex, IReadOnlyList<string> Paths) ParseSitemap(string xml, string publicHost)
    {
        using var textReader = new StringReader(xml);
        using var reader = XmlReader.Create(textReader, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
        var root = XDocument.Load(reader).Root!;
        var isIndex = root.Name.LocalName == "sitemapindex";
        var entryName = isIndex ? "sitemap" : "url";
        var paths = new List<string>();
        foreach (var entry in root.Elements().Where(element => element.Name.LocalName == entryName))
        {
            var location = entry.Elements().FirstOrDefault(element => element.Name.LocalName == "loc")?.Value.Trim();
            if (Uri.TryCreate(location, UriKind.Absolute, out var address)
                && string.Equals(address.Host, publicHost, StringComparison.OrdinalIgnoreCase)
                && address.AbsolutePath.Length <= AnchorExtractor.MaximumPathLength)
            {
                paths.Add(address.AbsolutePath);
            }
        }

        return (isIndex, paths);
    }

    /// <summary>Joined as text: resolving a path such as <c>//other.example/</c> against the base address would change the host.</summary>
    internal static Uri BuildAddress(string baseAddress, string path)
    {
        if (!path.StartsWith('/'))
        {
            throw new ArgumentException($"'{path}' is not a path of the site.", nameof(path));
        }

        return new Uri(new Uri(baseAddress).GetLeftPart(UriPartial.Authority) + path);
    }

    private static TimeSpan Positive(TimeSpan duration) => duration > TimeSpan.Zero ? duration : TimeSpan.FromMilliseconds(1);
}

/// <summary>The sitemap paths in ordinal order, or the deferred answer that stopped the read.</summary>
public sealed record SitemapPaths(IReadOnlySet<string>? Paths, CrawlResponse? Deferred);
