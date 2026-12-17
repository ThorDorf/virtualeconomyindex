using System.Net;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

public sealed class RecordedResponseHandlerTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("recorded-response-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public async Task MappedFileIsReturned()
    {
        string file = WriteFile("prices.json", """[{"name":"AK-47 | Redline"}]""");
        using RecordedResponseHandler handler = new();
        handler.Map(HttpMethod.Get, "/v1/prices", file);
        using HttpClient client = CreateClient(handler);

        using HttpResponseMessage response = await client.GetAsync(new Uri("/v1/prices?app=730", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("""[{"name":"AK-47 | Redline"}]""", await response.Content.ReadAsStringAsync());
        Assert.Single(handler.ReceivedRequests);
    }

    [Fact]
    public async Task LongestMatchingPrefixWins()
    {
        string shortFile = WriteFile("short.json", "short");
        string longFile = WriteFile("long.json", "long");
        using RecordedResponseHandler handler = new();
        handler.Map(HttpMethod.Get, "/v1/", shortFile);
        handler.Map(HttpMethod.Get, "/v1/prices?app=730", longFile);
        using HttpClient client = CreateClient(handler);

        string longBody = await client.GetStringAsync(new Uri("/v1/prices?app=730&page=2", UriKind.Relative));
        string shortBody = await client.GetStringAsync(new Uri("/v1/items", UriKind.Relative));

        Assert.Equal("long", longBody);
        Assert.Equal("short", shortBody);
    }

    [Fact]
    public async Task UnmappedRequestThrowsWithTheUrl()
    {
        using RecordedResponseHandler handler = new();
        handler.Map(HttpMethod.Get, "/v1/prices", WriteFile("prices.json", "[]"));
        using HttpClient client = CreateClient(handler);

        InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => client.GetAsync(new Uri("/v2/other?x=1", UriKind.Relative)));

        Assert.Contains("https://api.example.test/v2/other?x=1", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MethodMustMatch()
    {
        using RecordedResponseHandler handler = new();
        handler.Map(HttpMethod.Get, "/v1/prices", WriteFile("prices.json", "[]"));
        using HttpClient client = CreateClient(handler);
        using HttpRequestMessage request = new(HttpMethod.Post, new Uri("/v1/prices", UriKind.Relative));

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.SendAsync(request));
    }

    [Fact]
    public async Task MapStatusReturnsTheStatusAndRetryAfter()
    {
        using RecordedResponseHandler handler = new();
        handler.MapStatus(HttpMethod.Get, "/v1/prices", HttpStatusCode.TooManyRequests, TimeSpan.FromSeconds(90));
        using HttpClient client = CreateClient(handler);

        using HttpResponseMessage response = await client.GetAsync(new Uri("/v1/prices", UriKind.Relative));

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal(TimeSpan.FromSeconds(90), response.Headers.RetryAfter?.Delta);
    }

    [Fact]
    public async Task MapStatusWithoutRetryAfterSendsNoHeader()
    {
        using RecordedResponseHandler handler = new();
        handler.MapStatus(HttpMethod.Get, "/v1/prices", HttpStatusCode.InternalServerError);
        using HttpClient client = CreateClient(handler);

        using HttpResponseMessage response = await client.GetAsync(new Uri("/v1/prices", UriKind.Relative));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Null(response.Headers.RetryAfter);
    }

    [Fact]
    public async Task MapAcceptsStatusAndContentType()
    {
        using RecordedResponseHandler handler = new();
        handler.Map(HttpMethod.Get, "/v1/prices", WriteFile("error.json", "{}"), HttpStatusCode.BadRequest, "text/plain");
        using HttpClient client = CreateClient(handler);

        using HttpResponseMessage response = await client.GetAsync(new Uri("/v1/prices", UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
    }

    private static HttpClient CreateClient(RecordedResponseHandler handler) =>
        new(handler, disposeHandler: false) { BaseAddress = new Uri("https://api.example.test/") };

    private string WriteFile(string name, string content)
    {
        string path = Path.Combine(folder, name);
        File.WriteAllText(path, content);
        return path;
    }
}
