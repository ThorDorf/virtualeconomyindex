using System.Globalization;
using System.Net;
using System.Net.Http.Headers;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.Scryfall;

/// <summary>How the fake download host answers.</summary>
internal enum ScryfallDownloadServerMode
{
    /// <summary>206 with the requested bytes and a correct <c>Content-Range</c>, as the download host is documented to do.</summary>
    Normal,

    /// <summary>200 with the whole file, ignoring the <c>Range</c> header.</summary>
    IgnoreRange,

    /// <summary>206 with the requested bytes and a <c>Content-Encoding: gzip</c> header.</summary>
    ContentEncoding,

    /// <summary>206 with a <c>Content-Range</c> whose total is one byte more than the file.</summary>
    WrongTotal,
}

/// <summary>
/// The primary handler of the connector's client in the tests: requests to <c>data.scryfall.io</c> are answered from
/// in-memory files with <c>Range</c> support; every other request goes to the <see cref="VirtualEconomyIndex.Ingestion.Shared.RecordedResponseHandler"/>.
/// No request leaves the process.
/// </summary>
internal sealed class ScryfallDownloadServer(HttpMessageHandler recordedResponses) : HttpMessageHandler
{
    public const string DownloadHost = "data.scryfall.io";

    private readonly HttpMessageInvoker recordedResponseInvoker = new(recordedResponses, disposeHandler: false);
    private readonly Dictionary<string, byte[]> files = new(StringComparer.Ordinal);
    private readonly HashSet<string> missingPaths = new(StringComparer.Ordinal);
    private readonly List<HttpRequestMessage> downloadRequests = [];
    private readonly Lock gate = new();

    public ScryfallDownloadServerMode Mode { get; set; } = ScryfallDownloadServerMode.Normal;

    /// <summary>The download requests received, in order.</summary>
    public IReadOnlyList<HttpRequestMessage> DownloadRequests
    {
        get
        {
            lock (gate)
            {
                return [.. downloadRequests];
            }
        }
    }

    public void Serve(string path, byte[] content)
    {
        lock (gate)
        {
            files[path] = content;
            missingPaths.Remove(path);
        }
    }

    public void Remove(string path)
    {
        lock (gate)
        {
            files.Remove(path);
            missingPaths.Add(path);
        }
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Uri uri = request.RequestUri!;
        if (!uri.IsAbsoluteUri || uri.Host != DownloadHost)
        {
            return await recordedResponseInvoker.SendAsync(request, cancellationToken);
        }

        byte[]? content;
        lock (gate)
        {
            downloadRequests.Add(request);
            files.TryGetValue(uri.AbsolutePath, out content);
        }

        if (content is null)
        {
            return new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = request, Content = new ByteArrayContent([]) };
        }

        if (Mode == ScryfallDownloadServerMode.IgnoreRange || request.Headers.Range is null)
        {
            return Respond(request, HttpStatusCode.OK, content, null);
        }

        RangeItemHeaderValue range = request.Headers.Range.Ranges.Single();
        long from = range.From!.Value;
        long to = Math.Min(range.To ?? (content.Length - 1), content.Length - 1);
        byte[] part = content[(int)from..(int)(to + 1)];
        long total = Mode == ScryfallDownloadServerMode.WrongTotal ? content.Length + 1 : content.Length;
        HttpResponseMessage response = Respond(request, HttpStatusCode.PartialContent, part, new ContentRangeHeaderValue(from, to, total));
        if (Mode == ScryfallDownloadServerMode.ContentEncoding)
        {
            response.Content.Headers.ContentEncoding.Add("gzip");
        }

        return response;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            recordedResponseInvoker.Dispose();
        }

        base.Dispose(disposing);
    }

    private static HttpResponseMessage Respond(HttpRequestMessage request, HttpStatusCode statusCode, byte[] body, ContentRangeHeaderValue? contentRange)
    {
        HttpResponseMessage response = new(statusCode) { RequestMessage = request, Content = new ByteArrayContent(body) };
        response.Content.Headers.ContentType = new MediaTypeHeaderValue("application/gzip");
        response.Content.Headers.ContentLength = body.Length;
        response.Content.Headers.ContentRange = contentRange;
        response.Headers.AcceptRanges.Add("bytes");
        response.Headers.Date = DateTimeOffset.Parse("2026-12-20T10:00:00Z", CultureInfo.InvariantCulture);
        return response;
    }
}
