using System.Net;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>The checks that need the whole crawl: sitemaps, internal links and reachability. Rules are named after the methods.</summary>
public static class SiteGraphChecks
{
    private const string HomePath = "/";

    private const int MaximumSourcesInDetail = 3;

    /// <summary>Every sitemap address answers 200, is indexable and self-canonical, and is listed once (section 4.6).</summary>
    public static IReadOnlyList<CrawlFailure> SitemapEntries(SiteCrawl crawl)
    {
        ArgumentNullException.ThrowIfNull(crawl);

        var failures = new List<CrawlFailure>();
        foreach (var page in crawl.Pages.Where(page => page.SitemapFiles.Count > 0))
        {
            void Fail(string detail) => failures.Add(new CrawlFailure(page.Path, nameof(SitemapEntries), detail));

            if (page.SitemapFiles.Count > 1)
            {
                Fail($"listed {page.SitemapFiles.Count} times: {string.Join(", ", page.SitemapFiles)}");
            }

            if (page.StatusCode != HttpStatusCode.OK)
            {
                Fail($"listed in {page.SitemapFiles[0]} and answers {(int)page.StatusCode}");
                continue;
            }

            if (!page.IsIndexable)
            {
                Fail($"listed in {page.SitemapFiles[0]} and is not indexable");
            }

            var canonical = page.Document?.QuerySelector("link[rel='canonical']")?.GetAttribute("href");
            if (canonical != CommonChecks.PublicOrigin + page.Path)
            {
                Fail($"canonical '{canonical}'");
            }
        }

        return failures;
    }

    /// <summary>
    /// No internal link leads to anything but a served page: not to a 404, a 410, a redirect or a <c>Hidden</c> page. The
    /// failure names the target, because one missing page breaks a link on many pages.
    /// </summary>
    public static IReadOnlyList<CrawlFailure> InternalLinks(SiteCrawl crawl)
    {
        ArgumentNullException.ThrowIfNull(crawl);

        return crawl.Pages
            .Where(page => page.LinkedFromPaths.Count > 0)
            .Where(page => page.StatusCode != HttpStatusCode.OK || page.StoredState == IndexState.Hidden)
            .Select(page => new CrawlFailure(
                page.Path,
                nameof(InternalLinks),
                $"answers {(int)page.StatusCode}, stored state {page.StoredState?.ToString() ?? "none"}; linked from {DescribeSources(page)}"))
            .ToList();
    }

    /// <summary>
    /// Every indexable page can be reached from the home page through links (section 6). An address whose canonical is the
    /// bare address is not a page of its own and is left out.
    /// </summary>
    public static IReadOnlyList<CrawlFailure> Reachability(SiteCrawl crawl)
    {
        ArgumentNullException.ThrowIfNull(crawl);

        var targetsBySource = crawl.Pages
            .SelectMany(page => page.LinkedFromPaths.Select(source => (Source: source, Target: page.Path)))
            .ToLookup(link => link.Source, link => link.Target, StringComparer.Ordinal);
        var reached = new HashSet<string>(StringComparer.Ordinal) { HomePath };
        var pending = new Queue<string>(reached);
        while (pending.TryDequeue(out var source))
        {
            foreach (var target in targetsBySource[source].Where(reached.Add))
            {
                pending.Enqueue(target);
            }
        }

        return crawl.HtmlPages
            .Where(page => page.IsIndexable && page.Path == page.ExpectedCanonicalPath && !reached.Contains(page.Path))
            .Select(page => new CrawlFailure(page.Path, nameof(Reachability), "no chain of links leads here from /"))
            .ToList();
    }

    private static string DescribeSources(CrawledPage page)
    {
        var sources = page.LinkedFromPaths.Order(StringComparer.Ordinal).ToList();
        var shown = string.Join(", ", sources.Take(MaximumSourcesInDetail));
        return sources.Count > MaximumSourcesInDetail ? $"{shown} and {sources.Count - MaximumSourcesInDetail} more" : shown;
    }
}
