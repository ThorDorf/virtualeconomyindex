using System.Net;
using System.Text;

namespace VirtualEconomyIndex.Web.Tests.Seo.LaunchChecklist;

/// <summary>Answers requests from a function and records them; nothing leaves the process. Unmatched requests get 404.</summary>
internal sealed class StubOriginHandler(Func<HttpRequestMessage, HttpResponseMessage?> respond) : HttpMessageHandler
{
    public const string Origin = "https://virtualeconomyindex.com/";

    public List<HttpRequestMessage> Requests { get; } = [];

    public static HttpResponseMessage Respond(HttpStatusCode status, string body = "", params (string Name, string Value)[] headers)
    {
        var response = new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "text/html") };
        foreach (var (name, value) in headers)
        {
            Assert.True(response.Headers.TryAddWithoutValidation(name, value));
        }

        return response;
    }

    public static HttpClient Client(Func<HttpRequestMessage, HttpResponseMessage?> respond) => new(new StubOriginHandler(respond));

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return Task.FromResult(respond(request) ?? Respond(HttpStatusCode.NotFound));
    }
}
