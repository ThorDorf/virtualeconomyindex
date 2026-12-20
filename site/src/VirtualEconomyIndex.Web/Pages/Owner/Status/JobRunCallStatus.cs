namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>The last call of <c>/jobs/run</c>, from the <c>job_state</c> row <c>JobRunEndpoint</c>. Null times mean no call was ever recorded.</summary>
public sealed record JobRunCallStatus(DateTime? StartedAtUtc, DateTime? FinishedAtUtc, string? Summary);
