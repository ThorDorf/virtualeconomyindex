using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;

/// <summary>The columns of one <c>connector_health</c> row that the checks read.</summary>
public sealed record ConnectorHealthRow(
    string ConnectorName,
    DateTime? LastSuccessAtUtc,
    int LastFetchedCount,
    int LastUnmatchedCount,
    int LastRejectedCount);

/// <summary>The summaries of one enabled, displayed marketplace and how many of them were seen recently.</summary>
public sealed record MarketplaceSummaryFreshnessRow(string ConnectorName, string MarketplaceName, long SummaryCount, long FreshCount);

/// <summary>Variants with enough current asks, and how many of them have fewer asks in their reference price than current asks.</summary>
public sealed record ReferenceAskCoverageRow(long VariantCount, long ExcludedVariantCount);

/// <summary>The newest statuses of one job, newest first.</summary>
public sealed record JobRunStatusRow(string JobName, IReadOnlyList<JobRunStatus> NewestStatuses);
