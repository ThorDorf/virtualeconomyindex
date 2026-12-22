using System.Net;
using AngleSharp.Html.Dom;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>
/// One address the crawler asked for, with everything the checks need, so that every check is a pure function.
/// </summary>
/// <param name="Path">The path with its query string, as the link or the sitemap wrote it.</param>
/// <param name="StatusCode">The first answer; the crawler does not follow redirects.</param>
/// <param name="Headers">Response and content headers.</param>
/// <param name="Document">The parsed page; <c>null</c> unless the answer is 200 with content type <c>text/html</c>.</param>
/// <param name="LinkedFromPaths">Every crawled page with a link to this address.</param>
public sealed record CrawledPage(
    string Path,
    HttpStatusCode StatusCode,
    IReadOnlyDictionary<string, string> Headers,
    IHtmlDocument? Document,
    IReadOnlyCollection<string> LinkedFromPaths)
{
    /// <summary>The path without its query string.</summary>
    public string BarePath { get; } = Path.Split('?')[0];

    public CrawlPageType PageType { get; } = CrawlPageTypeClassifier.Classify(Path);

    /// <summary>
    /// The answer of "What if you had bought it?" to the question in its address: served and shared, never indexed. The other
    /// calculators stay indexable with a query, and their canonical names the page without one.
    /// </summary>
    public bool IsToolAnswer => BarePath.EndsWith("/tools/what-if-you-had-bought/", StringComparison.Ordinal) && Path != BarePath;

    /// <summary>The state stored for <see cref="BarePath"/>; <c>null</c> when the path has no row.</summary>
    public IndexState? StoredState { get; init; }

    /// <summary>The sitemap files that list <see cref="Path"/>, once per entry.</summary>
    public IReadOnlyList<string> SitemapFiles { get; init; } = [];

    /// <summary>The status of a repeat request with <c>If-None-Match</c>; <c>null</c> when the page sent no <c>ETag</c>.</summary>
    public HttpStatusCode? RepeatStatusCode { get; init; }

    /// <summary>The answers to <c>?page=1</c> and to the page after the last; only for the first page of a paged list.</summary>
    public PaginationProbe? Pagination { get; init; }

    /// <summary>The page number of a <c>?page=n</c> address, otherwise 1.</summary>
    public int PageNumber => Path == $"{BarePath}?page={ReadPageNumber()}" ? ReadPageNumber() : 1;

    /// <summary>The canonical path this address must name (playbook section 3.6): only a sole <c>page</c> of 2 or more is kept.</summary>
    public string ExpectedCanonicalPath => PageNumber >= 2 ? Path : BarePath;

    public string? Header(string name) => Headers.TryGetValue(name, out var value) ? value : null;

    /// <summary>Whether search engines may index the page: its stored state, or for a page without a row its robots meta.</summary>
    public bool IsIndexable => StoredState is { } state
        ? state == IndexState.Indexable
        : Document?.QuerySelector("meta[name='robots']")?.GetAttribute("content")?.StartsWith("index", StringComparison.Ordinal) == true;

    private int ReadPageNumber()
    {
        const string prefix = "?page=";
        var query = Path[BarePath.Length..];
        return query.StartsWith(prefix, StringComparison.Ordinal)
            && int.TryParse(query[prefix.Length..], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var number)
                ? number
                : 1;
    }
}
