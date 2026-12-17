using System.Globalization;
using System.Net;
using System.Net.Http.Headers;

namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>
/// An <see cref="HttpMessageHandler"/> that answers from recorded files instead of the network (architecture
/// section 5.3). A request is matched by method and by the longest registered prefix of its path and query; a request
/// that matches nothing throws <see cref="InvalidOperationException"/> naming the URL, so a test can never reach a real host.
/// </summary>
public sealed class RecordedResponseHandler : HttpMessageHandler
{
    private readonly Lock gate = new();
    private readonly List<RecordedRoute> routes = [];
    private readonly List<HttpRequestMessage> receivedRequests = [];

    /// <summary>Every request received so far, in arrival order (a snapshot).</summary>
    public IReadOnlyList<HttpRequestMessage> ReceivedRequests
    {
        get
        {
            lock (gate)
            {
                return [.. receivedRequests];
            }
        }
    }

    /// <summary>Answers requests whose path and query start with <paramref name="pathAndQueryPrefix"/> with the bytes of a file.</summary>
    public RecordedResponseHandler Map(
        HttpMethod method,
        string pathAndQueryPrefix,
        string fixtureFilePath,
        HttpStatusCode statusCode = HttpStatusCode.OK,
        string contentType = "application/json")
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(pathAndQueryPrefix);
        ArgumentException.ThrowIfNullOrWhiteSpace(fixtureFilePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);

        AddRoute(new RecordedRoute(method, pathAndQueryPrefix, statusCode, fixtureFilePath, contentType, RetryAfter: null));
        return this;
    }

    /// <summary>Answers requests whose path and query start with <paramref name="pathAndQueryPrefix"/> with a status and an empty body.</summary>
    public RecordedResponseHandler MapStatus(
        HttpMethod method,
        string pathAndQueryPrefix,
        HttpStatusCode statusCode,
        TimeSpan? retryAfter = null)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(pathAndQueryPrefix);

        AddRoute(new RecordedRoute(method, pathAndQueryPrefix, statusCode, FixtureFilePath: null, ContentType: null, retryAfter));
        return this;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Uri requestUri = request.RequestUri
            ?? throw new InvalidOperationException("A recorded response handler received a request without a URL.");
        string pathAndQuery = requestUri.IsAbsoluteUri ? requestUri.PathAndQuery : requestUri.OriginalString;

        RecordedRoute? route;
        lock (gate)
        {
            receivedRequests.Add(request);
            route = routes
                .Where(candidate => candidate.Method == request.Method
                    && pathAndQuery.StartsWith(candidate.PathAndQueryPrefix, StringComparison.Ordinal))
                .OrderByDescending(candidate => candidate.PathAndQueryPrefix.Length)
                .FirstOrDefault();
        }

        if (route is null)
        {
            throw new InvalidOperationException(
                string.Create(CultureInfo.InvariantCulture, $"No recorded response is mapped for {request.Method} {requestUri}."));
        }

        HttpResponseMessage response = new(route.StatusCode) { RequestMessage = request };
        if (route.FixtureFilePath is not null)
        {
            byte[] bytes = await File.ReadAllBytesAsync(route.FixtureFilePath, cancellationToken);
            response.Content = new ByteArrayContent(bytes);
            response.Content.Headers.ContentType = new MediaTypeHeaderValue(route.ContentType!);
        }
        else
        {
            response.Content = new ByteArrayContent([]);
        }

        if (route.RetryAfter is { } retryAfter)
        {
            response.Headers.RetryAfter = new RetryConditionHeaderValue(retryAfter);
        }

        return response;
    }

    private void AddRoute(RecordedRoute route)
    {
        lock (gate)
        {
            routes.RemoveAll(existing => existing.Method == route.Method
                && string.Equals(existing.PathAndQueryPrefix, route.PathAndQueryPrefix, StringComparison.Ordinal));
            routes.Add(route);
        }
    }

    private sealed record RecordedRoute(
        HttpMethod Method,
        string PathAndQueryPrefix,
        HttpStatusCode StatusCode,
        string? FixtureFilePath,
        string? ContentType,
        TimeSpan? RetryAfter);
}
