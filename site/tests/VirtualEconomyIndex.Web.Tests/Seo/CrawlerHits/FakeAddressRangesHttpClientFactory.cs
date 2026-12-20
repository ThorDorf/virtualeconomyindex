using System.Net;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlerHits;

/// <summary>Serves recorded address-range files by URL; a URL in <see cref="FailingUrls"/> answers 503. Nothing reaches the network.</summary>
public sealed class FakeAddressRangesHttpClientFactory : IHttpClientFactory, IDisposable
{
    private readonly Handler handler = new();

    public Dictionary<string, string> Files => handler.Files;

    public HashSet<string> FailingUrls => handler.FailingUrls;

    public List<string> RequestedUrls => handler.RequestedUrls;

    public List<string?> RequestedClientNames { get; } = [];

    public HttpClient CreateClient(string name)
    {
        RequestedClientNames.Add(name);
        return new HttpClient(handler, disposeHandler: false);
    }

    public void Dispose() => handler.Dispose();

    public static string ReadFixture(string fileName)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName, "tests", "VirtualEconomyIndex.Web.Tests", "Seo", "CrawlerHits", "Fixtures", fileName);
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"The fixture {fileName} was not found above {AppContext.BaseDirectory}.");
    }

    private sealed class Handler : HttpMessageHandler
    {
        public Dictionary<string, string> Files { get; } = new(StringComparer.Ordinal);

        public HashSet<string> FailingUrls { get; } = new(StringComparer.Ordinal);

        public List<string> RequestedUrls { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.AbsoluteUri;
            RequestedUrls.Add(url);
            if (FailingUrls.Contains(url) || !Files.TryGetValue(url, out var content))
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(content) });
        }
    }
}
