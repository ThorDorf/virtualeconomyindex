using System.Runtime.InteropServices;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;

/// <summary>One <c>page_index_states</c> row as the link graph needs it.</summary>
public sealed record LinkGraphPage(int Identifier, string UrlPath, IndexState State);

/// <summary>The measures of one page. <paramref name="ClickDepth"/> is null when the home page does not lead to it.</summary>
public sealed record PageLinkMeasures(int PageIdentifier, int InboundLinkCount, byte? ClickDepth);

/// <summary>The finished graph: the measures of every page, the orphan report and the number of links.</summary>
public sealed record LinkGraphResult(IReadOnlyList<PageLinkMeasures> Measures, LinkGraphReport Report, int LinkCount);

/// <summary>
/// Computes the measures and the orphan report from the links of one crawl, without database or network. A source is a
/// <c>page_index_states</c> identifier, or a negative number for a crawled page without a row (the home page and hubs of the static
/// sitemap). Every served source gives an inbound link, <c>NoIndex</c> pages included: catalogue pages become <c>Indexable</c> only
/// through a cohort, so counting links from <c>Indexable</c> pages alone would block the release that waits for them.
/// A page's link to itself is not an inbound link either: every page has one through its "skip to content" anchor.
/// </summary>
public sealed class LinkGraphBuilder
{
    public const string HomePath = "/";

    private readonly IReadOnlyList<LinkGraphPage> pages;
    private readonly IReadOnlySet<string> redirectPaths;
    private readonly Dictionary<string, LinkGraphPage> pagesByPath;
    private readonly Dictionary<string, int> sourcesByPath;
    private readonly HashSet<int> indexableIdentifiers;
    private readonly HashSet<int> hiddenIdentifiers;
    private readonly Dictionary<int, List<int>> targetsBySource = [];
    private readonly Dictionary<int, int> inboundLinkCounts = [];
    private readonly HashSet<string> linkedPaths = new(StringComparer.Ordinal);
    private int linkCount;
    private int linksToHiddenPagesCount;
    private int linksToRedirectsCount;
    private int linksToMissingPagesCount;

    public LinkGraphBuilder(
        IReadOnlyList<LinkGraphPage> pages,
        IReadOnlySet<string> redirectPaths,
        IReadOnlyDictionary<string, int> pagesWithoutRow)
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(redirectPaths);
        ArgumentNullException.ThrowIfNull(pagesWithoutRow);

        this.pages = pages;
        this.redirectPaths = redirectPaths;
        pagesByPath = pages.ToDictionary(page => page.UrlPath, StringComparer.Ordinal);
        sourcesByPath = new Dictionary<string, int>(pagesWithoutRow, StringComparer.Ordinal);
        foreach (var page in pages)
        {
            sourcesByPath[page.UrlPath] = page.Identifier;
        }

        indexableIdentifiers = [.. pages.Where(page => page.State == IndexState.Indexable).Select(page => page.Identifier)];
        hiddenIdentifiers = [.. pages.Where(page => page.State == IndexState.Hidden).Select(page => page.Identifier)];
    }

    /// <summary>Adds one distinct link. <paramref name="requestedStatus"/> is what a request gave; it counts only for a path that is neither a page nor a redirect.</summary>
    public void AddLink(int sourceIdentifier, string targetPath, InternalLinkTargetStatus requestedStatus)
    {
        ArgumentNullException.ThrowIfNull(targetPath);

        linkCount++;
        if (indexableIdentifiers.Contains(sourceIdentifier))
        {
            switch (StatusOf(targetPath, requestedStatus))
            {
                case InternalLinkTargetStatus.Hidden:
                    linksToHiddenPagesCount++;
                    break;
                case InternalLinkTargetStatus.Redirect:
                    linksToRedirectsCount++;
                    break;
                case InternalLinkTargetStatus.NotFound:
                    linksToMissingPagesCount++;
                    break;
            }
        }

        var isKnown = sourcesByPath.TryGetValue(targetPath, out var targetIdentifier);
        if (isKnown && targetIdentifier == sourceIdentifier)
        {
            return;
        }

        linkedPaths.Add(targetPath);
        if (!isKnown)
        {
            return;
        }

        ref var targets = ref CollectionsMarshal.GetValueRefOrAddDefault(targetsBySource, sourceIdentifier, out _);
        (targets ??= []).Add(targetIdentifier);
        if (!hiddenIdentifiers.Contains(sourceIdentifier))
        {
            inboundLinkCounts[targetIdentifier] = inboundLinkCounts.GetValueOrDefault(targetIdentifier) + 1;
        }
    }

    public LinkGraphResult Build(
        DateOnly reportDate,
        DateTime calculatedAtUtc,
        int crawledPageCount,
        IEnumerable<string> sitemapPaths,
        int minimumInboundLinks,
        int maximumClickDepth)
    {
        ArgumentNullException.ThrowIfNull(sitemapPaths);

        var depths = ComputeDepths();
        var measures = new List<PageLinkMeasures>(pages.Count);
        var belowMinimumCount = 0;
        var beyondMaximumCount = 0;
        foreach (var page in pages)
        {
            var inboundLinkCount = inboundLinkCounts.GetValueOrDefault(page.Identifier);
            byte? depth = depths.TryGetValue(page.Identifier, out var found) ? (byte)Math.Min(found, byte.MaxValue) : null;
            measures.Add(new PageLinkMeasures(page.Identifier, inboundLinkCount, depth));
            if (page.State == IndexState.Indexable)
            {
                belowMinimumCount += inboundLinkCount < minimumInboundLinks ? 1 : 0;
                beyondMaximumCount += depth is null || depth > maximumClickDepth ? 1 : 0;
            }
        }

        // The home page is where every visit starts, so it needs no link.
        var unlinkedCount = sitemapPaths.Count(path => path != HomePath && !linkedPaths.Contains(path));
        var report = new LinkGraphReport
        {
            ReportDate = reportDate,
            CrawledPageCount = crawledPageCount,
            IndexablePageCount = indexableIdentifiers.Count,
            PagesBelowMinimumInboundLinksCount = belowMinimumCount,
            PagesBeyondMaximumClickDepthCount = beyondMaximumCount,
            LinksToHiddenPagesCount = linksToHiddenPagesCount,
            LinksToRedirectsCount = linksToRedirectsCount,
            LinksToMissingPagesCount = linksToMissingPagesCount,
            UnlinkedSitemapUrlCount = unlinkedCount,
            PassesCheck = belowMinimumCount + beyondMaximumCount + linksToHiddenPagesCount + linksToRedirectsCount
                + linksToMissingPagesCount + unlinkedCount == 0,
            CalculatedAtUtc = calculatedAtUtc,
        };
        return new LinkGraphResult(measures, report, linkCount);
    }

    private InternalLinkTargetStatus StatusOf(string targetPath, InternalLinkTargetStatus requestedStatus)
    {
        if (pagesByPath.TryGetValue(targetPath, out var page))
        {
            return page.State == IndexState.Hidden ? InternalLinkTargetStatus.Hidden : InternalLinkTargetStatus.Available;
        }

        return redirectPaths.Contains(targetPath) ? InternalLinkTargetStatus.Redirect : requestedStatus;
    }

    private Dictionary<int, int> ComputeDepths()
    {
        var depths = new Dictionary<int, int>();
        if (!sourcesByPath.TryGetValue(HomePath, out var home))
        {
            return depths;
        }

        depths[home] = 0;
        var queue = new Queue<int>([home]);
        while (queue.TryDequeue(out var source))
        {
            foreach (var target in targetsBySource.GetValueOrDefault(source) ?? [])
            {
                if (depths.TryAdd(target, depths[source] + 1))
                {
                    queue.Enqueue(target);
                }
            }
        }

        return depths;
    }
}
