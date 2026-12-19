using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.SearchDocumentRefreshJob;

/// <summary>
/// Rebuilds the site search table by calling <see cref="ISearchDocumentBuilder.RebuildAsync"/> once for each
/// <see cref="SearchDocumentType"/> (architecture section 4.2, task ING-045). The job holds no text rule of its own: the
/// builder decides what a document contains, upserts only the rows that differ and deletes the documents that no longer
/// qualify. One document type is one step unit; a step stops before the deadline and saves the next type, so the next
/// <c>/jobs/run</c> call continues there. Every unit is idempotent, so a repeated step changes nothing.
/// </summary>
public sealed partial class SearchDocumentRefreshJob(
    ISearchDocumentBuilder searchDocumentBuilder,
    TimeProvider timeProvider,
    ILogger<SearchDocumentRefreshJob> logger) : IBackgroundJob
{
    public string Name => nameof(SearchDocumentRefreshJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var documentTypes = Enum.GetValues<SearchDocumentType>();
        var state = SearchDocumentRefreshJobState.Parse(context.SavedState, documentTypes.Length);
        var changedInStep = 0;
        var typesInStep = 0;

        for (var index = state.NextIndex; index < documentTypes.Length; index++)
        {
            if (typesInStep > 0 && timeProvider.GetUtcNow().UtcDateTime >= context.DeadlineUtc)
            {
                var remaining = documentTypes.Length - index;
                return JobStepResult.Continue(
                    new SearchDocumentRefreshJobState(index).Serialize(),
                    changedInStep,
                    0,
                    remaining,
                    $"Refreshed {typesInStep} document types with {changedInStep} rows changed; continuing with {documentTypes[index]}.");
            }

            var documentType = documentTypes[index];
            var changedRows = await searchDocumentBuilder.RebuildAsync(documentType, cancellationToken).ConfigureAwait(false);
            changedInStep += changedRows;
            typesInStep++;
            LogTypeRefreshed(logger, documentType, changedRows);
        }

        LogRunFinished(logger, documentTypes.Length, changedInStep);
        return JobStepResult.Completed(
            changedInStep,
            0,
            $"Refreshed {documentTypes.Length} document types with {changedInStep} rows changed.");
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Search documents of type {DocumentType} refreshed: {ChangedRows} rows changed.")]
    private static partial void LogTypeRefreshed(ILogger logger, SearchDocumentType documentType, int changedRows);

    [LoggerMessage(Level = LogLevel.Information, Message = "Search document refresh finished: {DocumentTypeCount} types, {ChangedRows} rows changed.")]
    private static partial void LogRunFinished(ILogger logger, int documentTypeCount, int changedRows);
}
