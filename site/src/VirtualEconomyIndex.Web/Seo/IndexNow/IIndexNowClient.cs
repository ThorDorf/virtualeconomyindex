namespace VirtualEconomyIndex.Web.Seo.IndexNow;

/// <summary>Submits changed paths to IndexNow, for manual and test submissions. The scheduled queue is <c>IndexNowSubmissionJob</c> in the worker.</summary>
public interface IIndexNowClient
{
    /// <param name="paths">Paths starting with <c>/</c>; they are made absolute from <c>Seo:PublicOrigin</c>.</param>
    /// <param name="cancellationToken">Cancels the submission.</param>
    Task<IndexNowResult> SubmitAsync(IReadOnlyCollection<string> paths, CancellationToken cancellationToken);
}
