namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>A warning or error from <c>application_log</c>, or a failed step from <c>job_runs.error_text</c> (then <see cref="Category"/> is the job name and <see cref="Level"/> is the step status).</summary>
public sealed record LogRow(DateTime AtUtc, string Level, string Category, string Message, string? ExceptionText);
