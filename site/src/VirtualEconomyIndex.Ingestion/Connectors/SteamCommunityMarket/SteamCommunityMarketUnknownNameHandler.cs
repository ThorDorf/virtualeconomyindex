using System.Net;
using System.Text;

namespace VirtualEconomyIndex.Ingestion.Connectors.SteamCommunityMarket;

/// <summary>
/// Steam is reported to answer an unknown name with status 500 and <c>{"success":false}</c>. That is an answer, not an outage, so it
/// is passed on as status 200. This handler is the innermost one: the retries and the circuit breaker never see such an answer.
/// </summary>
internal sealed class SteamCommunityMarketUnknownNameHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        HttpResponseMessage response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode != HttpStatusCode.InternalServerError)
        {
            return response;
        }

        string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!ReferenceEquals(SteamCommunityMarketResponseParser.Parse(body), SteamCommunityMarketPrice.Unsuccessful))
        {
            return response;
        }

        response.Dispose();
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            RequestMessage = request,
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
    }
}
