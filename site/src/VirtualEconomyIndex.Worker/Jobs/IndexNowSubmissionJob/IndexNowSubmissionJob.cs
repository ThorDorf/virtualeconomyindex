using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.IndexNowSubmissionJob;

/// <summary>
/// Every <c>Jobs:IndexNowSubmissionJob:IntervalSeconds</c> (900) announces changed pages to IndexNow, at most once per page per day
/// (task ING-043, decision SEO-5, search playbook section 4.8). One request carries at most <c>IndexNow:MaximumUrlsPerRequest</c> pages,
/// oldest change first. A page is marked only after status 200 or 202; 429 writes nothing and counts one failure so the next tick
/// retries; 403, 422 and every other status throw. The key is sent in the body and never logged.
/// Only the live site submits: any other database than <c>IndexNow:LiveDatabaseName</c> ends the step without a request.
/// </summary>
public sealed partial class IndexNowSubmissionJob(
    IIndexNowSubmissionStore store,
    IHttpClientFactory httpClientFactory,
    IOptions<IndexNowSubmissionJobOptions> options,
    TimeProvider timeProvider,
    ILogger<IndexNowSubmissionJob> logger) : IBackgroundJob
{
    public string Name => nameof(IndexNowSubmissionJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        if (!settings.Enabled || string.IsNullOrWhiteSpace(settings.Key))
        {
            return JobStepResult.Completed(0, 0, "disabled");
        }

        if (!string.Equals(store.DatabaseName, settings.LiveDatabaseName, StringComparison.OrdinalIgnoreCase))
        {
            return JobStepResult.Completed(0, 0, "IndexNow: not the live database, nothing submitted");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var todayStartUtc = DateTime.SpecifyKind(now.Date, DateTimeKind.Utc);
        var pages = await store.ReadPendingPagesAsync(todayStartUtc, settings.MaximumUrlsPerRequest, cancellationToken).ConfigureAwait(false);
        if (pages.Count == 0)
        {
            return JobStepResult.Completed(0, 0, "IndexNow: no changed pages to submit");
        }

        var body = new IndexNowRequestBody(
            settings.Host,
            settings.Key,
            string.Create(CultureInfo.InvariantCulture, $"https://{settings.Host}/{settings.Key}.txt"),
            [.. pages.Select(page => string.Create(CultureInfo.InvariantCulture, $"https://{settings.Host}{page.UrlPath}"))]);

        using var client = httpClientFactory.CreateClient(IndexNowSubmissionJobOptions.HttpClientName);
        using var response = await client.PostAsJsonAsync(new Uri(settings.Endpoint), body, cancellationToken).ConfigureAwait(false);
        var statusCode = (int)response.StatusCode;

        switch (statusCode)
        {
            case 200 or 202:
                var marked = await store.MarkSubmittedAsync([.. pages.Select(page => page.Identifier)], now, cancellationToken).ConfigureAwait(false);
                LogSubmitted(logger, pages.Count, statusCode);
                return JobStepResult.Completed(marked, 0, string.Create(CultureInfo.InvariantCulture, $"IndexNow: {pages.Count} pages submitted, status {statusCode}"));
            case 429:
                LogRateLimited(logger, pages.Count);
                return JobStepResult.Completed(0, 1, "IndexNow: rate limited (429); nothing marked, the next tick retries");
            case 403 or 422:
                LogKeyFileRejected(logger, statusCode);
                throw new InvalidOperationException(string.Create(CultureInfo.InvariantCulture, $"IndexNow rejected the key file (status {statusCode})."));
            default:
                throw new InvalidOperationException(string.Create(CultureInfo.InvariantCulture, $"IndexNow answered with the unexpected status {statusCode}."));
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "IndexNow accepted {SubmittedCount} pages with status {StatusCode}.")]
    private static partial void LogSubmitted(ILogger logger, int submittedCount, int statusCode);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "IndexNow answered 429 for {PageCount} pages; nothing was marked and the next tick retries.")]
    private static partial void LogRateLimited(ILogger logger, int pageCount);

    [LoggerMessage(EventId = 3, Level = LogLevel.Error, Message = "IndexNow rejected the key file with status {StatusCode}.")]
    private static partial void LogKeyFileRejected(ILogger logger, int statusCode);

    private sealed record IndexNowRequestBody(
        [property: JsonPropertyName("host")] string Host,
        [property: JsonPropertyName("key")] string Key,
        [property: JsonPropertyName("keyLocation")] string KeyLocation,
        [property: JsonPropertyName("urlList")] IReadOnlyList<string> UrlList);
}
