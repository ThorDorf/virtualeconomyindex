using System.Net;
using System.Text;

namespace VirtualEconomyIndex.Worker.Tests.Distribution;

/// <summary>Answers with prepared responses and keeps every request with its body; nothing touches the network.</summary>
internal sealed class RecordingHandler : HttpMessageHandler, IHttpClientFactory
{
    private readonly Queue<(HttpStatusCode StatusCode, string Body)> answers = new();

    public List<(HttpRequestMessage Request, string Body)> Requests { get; } = [];

    public RecordingHandler Answer(string body, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        answers.Enqueue((statusCode, body));
        return this;
    }

    public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add((request, request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken)));
        var (statusCode, body) = answers.Dequeue();
        return new HttpResponseMessage(statusCode) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }
}
