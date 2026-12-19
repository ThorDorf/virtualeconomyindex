#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Operations;
#pragma warning restore IDE0130

public sealed record IndexationDashboardLinkGraphReportReadModel(
    DateOnly ReportDate,
    int CrawledPageCount,
    int IndexablePageCount,
    int PagesBelowMinimumInboundLinksCount,
    int PagesBeyondMaximumClickDepthCount,
    int LinksToHiddenPagesCount,
    int LinksToRedirectsCount,
    int LinksToMissingPagesCount,
    int UnlinkedSitemapUrlCount,
    bool PassesCheck,
    DateTime CalculatedAtUtc);
