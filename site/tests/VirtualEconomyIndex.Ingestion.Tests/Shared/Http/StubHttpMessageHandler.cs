using System.Net;

namespace VirtualEconomyIndex.Ingestion.Tests.Shared.Http;

/// <summary>Primary handler for pipeline tests: records every request and answers from <see cref="Respond"/>.</summary>
internal sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Lock gate = new();
    private readonly List<RecordedRequest> requests = [];

    public Func<HttpRequestMessage, HttpResponseMessage> Respond { get; set; } =
        _ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("[]") };

    public IReadOnlyList<RecordedRequest> Requests
    {
        get
        {
            lock (gate)
            {
                return [.. requests];
            }
        }
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string userAgent = request.Headers.TryGetValues("User-Agent", out IEnumerable<string>? values)
            ? string.Join(' ', values)
            : string.Empty;
        lock (gate)
        {
            requests.Add(new RecordedRequest(request.RequestUri, userAgent));
        }

        HttpResponseMessage response = Respond(request);
        response.RequestMessage = request;
        return Task.FromResult(response);
    }

    internal sealed record RecordedRequest(Uri? RequestUri, string UserAgent);
}
