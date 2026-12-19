using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Operations;

/// <summary>Not cached: an owner-only view. At most two statements: the count and the page of rows.</summary>
internal sealed class LinkGraphProblemsQuery(
    VirtualEconomyIndexDbContext context,
    IOptions<LinkGraphProblemsOptions> options) : ILinkGraphProblemsQuery
{
    public async Task<LinkGraphProblemsReadModel> GetAsync(
        LinkGraphProblemType problemType,
        PagedRequest page,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(page);

        return problemType switch
        {
            LinkGraphProblemType.BelowMinimumInboundLinks => await ReadPagesAsync(problemType, BelowMinimumInboundLinks(), page, cancellationToken),
            LinkGraphProblemType.BeyondMaximumClickDepth => await ReadPagesAsync(problemType, BeyondMaximumClickDepth(), page, cancellationToken),
            LinkGraphProblemType.LinksToHiddenPages => await ReadLinksAsync(problemType, InternalLinkTargetStatus.Hidden, page, cancellationToken),
            LinkGraphProblemType.LinksToRedirects => await ReadLinksAsync(problemType, InternalLinkTargetStatus.Redirect, page, cancellationToken),
            LinkGraphProblemType.LinksToMissingPages => await ReadLinksAsync(problemType, InternalLinkTargetStatus.NotFound, page, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(problemType), problemType, "Unknown link graph problem type."),
        };
    }

    private IQueryable<PageIndexState> BelowMinimumInboundLinks()
    {
        var minimum = options.Value.MinimumInboundLinks;
        return Indexable().Where(state => state.InboundLinkCount < minimum);
    }

    /// <summary>A page with no click depth is unreachable and counts as beyond the maximum.</summary>
    private IQueryable<PageIndexState> BeyondMaximumClickDepth()
    {
        var maximum = options.Value.MaximumClickDepth;
        return Indexable().Where(state => state.ClickDepth == null || state.ClickDepth > maximum);
    }

    private IQueryable<PageIndexState> Indexable() =>
        context.Set<PageIndexState>().AsNoTracking().Where(state => state.State == IndexState.Indexable);

    private static async Task<LinkGraphProblemsReadModel> ReadPagesAsync(
        LinkGraphProblemType problemType,
        IQueryable<PageIndexState> problems,
        PagedRequest page,
        CancellationToken cancellationToken)
    {
        var totalCount = await problems.CountAsync(cancellationToken);
        if (totalCount == 0 || page.Offset >= totalCount)
        {
            return new LinkGraphProblemsReadModel(problemType, [], totalCount);
        }

        var rows = await problems
            .OrderBy(state => state.UrlPath)
            .Skip(page.Offset)
            .Take(page.PageSize)
            .Select(state => new { state.UrlPath, state.PageType, state.InboundLinkCount, state.ClickDepth })
            .ToListAsync(cancellationToken);

        var entries = rows
            .Select(row => new LinkGraphProblemEntryReadModel(row.UrlPath, row.PageType, row.InboundLinkCount, row.ClickDepth, null, null, null))
            .ToList();
        return new LinkGraphProblemsReadModel(problemType, entries, totalCount);
    }

    private async Task<LinkGraphProblemsReadModel> ReadLinksAsync(
        LinkGraphProblemType problemType,
        InternalLinkTargetStatus targetStatus,
        PagedRequest page,
        CancellationToken cancellationToken)
    {
        // The table has no index on target_status; a scan is accepted for this owner-only view.
        var problems = context.Set<InternalLink>().AsNoTracking().Where(link => link.TargetStatus == targetStatus);
        var totalCount = await problems.CountAsync(cancellationToken);
        if (totalCount == 0 || page.Offset >= totalCount)
        {
            return new LinkGraphProblemsReadModel(problemType, [], totalCount);
        }

        var rows = await problems
            .Join(
                context.Set<PageIndexState>(),
                link => link.SourcePageIdentifier,
                source => source.Identifier,
                (link, source) => new { SourceUrlPath = source.UrlPath, link.TargetUrlPath, link.TargetStatus, link.LinkCount })
            .OrderBy(row => row.SourceUrlPath)
            .ThenBy(row => row.TargetUrlPath)
            .Skip(page.Offset)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        var entries = rows
            .Select(row => new LinkGraphProblemEntryReadModel(row.SourceUrlPath, null, null, null, row.TargetUrlPath, row.TargetStatus, row.LinkCount))
            .ToList();
        return new LinkGraphProblemsReadModel(problemType, entries, totalCount);
    }
}
