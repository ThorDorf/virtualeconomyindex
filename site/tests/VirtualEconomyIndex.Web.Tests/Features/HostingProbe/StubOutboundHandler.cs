using System.Net;

namespace VirtualEconomyIndex.Web.Tests.Features.HostingProbe;

/// <summary>Answers the probe's outbound requests without the network: 200 for every address except <see cref="FailingHost"/>, which throws.</summary>
public sealed class StubOutboundHandler : HttpMessageHandler
{
    public const string FailingHost = "unreachable.example";

    public List<HttpRequestMessage> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        if (request.RequestUri?.Host == FailingHost)
        {
            throw new HttpRequestException("No such host is known.");
        }

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { RequestMessage = request });
    }
}
