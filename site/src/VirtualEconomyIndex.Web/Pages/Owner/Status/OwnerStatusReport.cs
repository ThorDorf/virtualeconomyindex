namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>Everything the status page shows, read at <see cref="ReadAtUtc"/>. <see cref="PageViews"/> is null when <c>visit_counters</c> does not exist.</summary>
public sealed record OwnerStatusReport(
    DateTime ReadAtUtc,
    JobRunCallStatus JobRunCall,
    IReadOnlyList<JobStatusRow> Jobs,
    IReadOnlyList<ConnectorStatusRow> Connectors,
    IReadOnlyList<FreshShareRow> FreshShares,
    IReadOnlyList<LogRow> LogRows,
    IReadOnlyList<LogRow> FailedStepRows,
    IReadOnlyList<PageViewRow>? PageViews,
    IReadOnlyList<VisitPageTypeRow> VisitPageTypes,
    IReadOnlyList<OutboundClickRow> OutboundClicks,
    IReadOnlyList<DataKeyRow> DataKeys,
    long DataRequestsWithoutKey,
    long DataRequestsWithoutKeyRefused,
    IReadOnlyList<TableSizeRow> TableSizes,
    DatabaseFacts DatabaseFacts,
    ProcessFacts Process);
