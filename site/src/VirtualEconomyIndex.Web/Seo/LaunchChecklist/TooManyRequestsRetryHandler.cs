using System.Net;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist;

/// <summary>Waits as long as <c>Retry-After</c> says (within the configured limit) and asks again after a 429.</summary>
public sealed class TooManyRequestsRetryHandler(IOptions<LaunchChecklistOptions> options, TimeProvider timeProvider) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var settings = options.Value;
        var maximumDelay = TimeSpan.FromSeconds(settings.MaximumRetryDelaySeconds);
        var response = await base.SendAsync(request, cancellationToken);
        for (var retry = 0; retry < settings.MaximumRetriesAfterTooManyRequests && response.StatusCode == HttpStatusCode.TooManyRequests; retry++)
        {
            var delay = response.Headers.RetryAfter?.Delta ?? maximumDelay;
            response.Dispose();
            await Task.Delay(delay < maximumDelay ? delay : maximumDelay, timeProvider, cancellationToken);

            // Every check sends GET requests without a body, so the same message can be sent again.
            using var again = new HttpRequestMessage(request.Method, request.RequestUri);
            foreach (var header in request.Headers)
            {
                again.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            response = await base.SendAsync(again, cancellationToken);
        }

        return response;
    }
}
