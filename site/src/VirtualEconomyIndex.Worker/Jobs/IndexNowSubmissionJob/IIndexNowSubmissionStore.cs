namespace VirtualEconomyIndex.Worker.Jobs.IndexNowSubmissionJob;

/// <summary>A page the job will announce: its row and its path with leading and trailing slash.</summary>
public sealed record IndexNowPage(int Identifier, string UrlPath);

/// <summary>Reads the pages that wait for an IndexNow submission and marks them after the service accepted them.</summary>
public interface IIndexNowSubmissionStore
{
    /// <summary>The name of the database the pages are read from.</summary>
    string DatabaseName { get; }

    /// <summary>
    /// Pages whose <c>content_changed_at_utc</c> is later than <c>index_now_submitted_at_utc</c> (or never submitted), not submitted
    /// since <paramref name="todayStartUtc"/>, and either <c>Indexable</c> or <c>NoIndex</c> with a release time; oldest change first.
    /// </summary>
    Task<IReadOnlyList<IndexNowPage>> ReadPendingPagesAsync(DateTime todayStartUtc, int limit, CancellationToken cancellationToken);

    /// <summary>Sets <c>index_now_submitted_at_utc</c> of the pages to <paramref name="submittedAtUtc"/>; returns the rows changed.</summary>
    Task<int> MarkSubmittedAsync(IReadOnlyList<int> identifiers, DateTime submittedAtUtc, CancellationToken cancellationToken);
}
