namespace VirtualEconomyIndex.Web.Seo.IndexNow;

/// <param name="SubmittedCount">Number of URLs in batches that were accepted.</param>
/// <param name="StatusCode">The HTTP status of the last request sent, or 0 when none was sent or the request failed before a response.</param>
/// <param name="Outcome">The outcome of the last request sent.</param>
public sealed record IndexNowResult(int SubmittedCount, int StatusCode, IndexNowOutcome Outcome);
