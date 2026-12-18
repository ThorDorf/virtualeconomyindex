using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Seo.IndexNow;

public sealed partial class IndexNowClient(
    HttpClient httpClient,
    IOptionsMonitor<IndexNowOptions> indexNowOptions,
    IOptions<SeoOptions> seoOptions,
    IAbsoluteUrlBuilder absoluteUrlBuilder,
    ILogger<IndexNowClient> logger) : IIndexNowClient
{
    public async Task<IndexNowResult> SubmitAsync(IReadOnlyCollection<string> paths, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(paths);

        var options = indexNowOptions.CurrentValue;
        if (!options.Enabled)
        {
            return new IndexNowResult(0, 0, IndexNowOutcome.Disabled);
        }

        var host = new Uri(seoOptions.Value.PublicOrigin).Authority;
        var keyLocation = absoluteUrlBuilder.Build("/" + options.Key + ".txt");
        var endpoint = new Uri(options.EndpointAddress);
        var uniqueAddresses = paths.Distinct(StringComparer.Ordinal).Select(absoluteUrlBuilder.Build).ToList();

        var submittedCount = 0;
        var lastStatusCode = 0;
        var lastOutcome = IndexNowOutcome.Accepted;
        foreach (var batch in uniqueAddresses.Chunk(options.MaximumUrlsPerRequest))
        {
            var body = new
            {
                host,
                key = options.Key,
                keyLocation,
                urlList = batch,
            };

            try
            {
                using var response = await httpClient.PostAsJsonAsync(endpoint, body, cancellationToken);
                lastStatusCode = (int)response.StatusCode;
            }
            catch (HttpRequestException exception)
            {
                LogRequestFailed(exception);
                return new IndexNowResult(submittedCount, 0, IndexNowOutcome.Failed);
            }

            lastOutcome = MapOutcome(lastStatusCode);
            if (lastOutcome == IndexNowOutcome.KeyRejected)
            {
                LogKeyRejected(lastStatusCode);
            }

            if (lastOutcome != IndexNowOutcome.Accepted)
            {
                return new IndexNowResult(submittedCount, lastStatusCode, lastOutcome);
            }

            submittedCount += batch.Length;
        }

        return new IndexNowResult(submittedCount, lastStatusCode, lastOutcome);
    }

    private static IndexNowOutcome MapOutcome(int statusCode) => statusCode switch
    {
        200 or 202 => IndexNowOutcome.Accepted,
        429 => IndexNowOutcome.RetryLater,
        403 or 422 => IndexNowOutcome.KeyRejected,
        _ => IndexNowOutcome.Failed,
    };

    [LoggerMessage(Level = LogLevel.Critical, Message = "IndexNow rejected the key with status {StatusCode}; the key file at the public origin does not match the configured key.")]
    private partial void LogKeyRejected(int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The IndexNow request failed before a response arrived.")]
    private partial void LogRequestFailed(Exception exception);
}
