using System.IO.Enumeration;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>
/// Names where a visit came from: our own mark on the link, else the site of the page before, else the app whose browser it is. Only the name of the site is
/// used, never the address of the page or words searched for.
/// </summary>
public sealed class VisitSourceReader(IOptions<VisitorOptions> options)
{
    private const string CampaignParameter = "utm_source";
    private const string WorldWideWebPrefix = "www.";
    private const int HostMaximumLength = 60;

    public string Read(HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var settings = options.Value;
        var campaign = request.Query[CampaignParameter].ToString();
        if (campaign.Length > 0
            && settings.Sources.Find(source => source.Campaigns.Contains(campaign, StringComparer.OrdinalIgnoreCase)) is { } marked)
        {
            return marked.Name;
        }

        if (!Uri.TryCreate(request.Headers[HeaderNames.Referer].ToString(), UriKind.Absolute, out var referrer) || referrer.Host.Length == 0)
        {
            var userAgent = request.Headers.UserAgent.ToString();
            if (settings.Sources.Find(source => source.AppTokens.Exists(token => userAgent.Contains(token, StringComparison.OrdinalIgnoreCase))) is { } app)
            {
                return app.Name;
            }

            return string.Equals(request.Headers["Sec-Fetch-Site"].ToString(), "cross-site", StringComparison.OrdinalIgnoreCase)
                ? settings.HiddenAddressSource
                : settings.NoAddressSource;
        }

        var host = referrer.IdnHost.ToLowerInvariant();
        if (settings.Sources.Find(source => source.Hosts.Exists(pattern => FileSystemName.MatchesSimpleExpression(pattern, host))) is { } known)
        {
            return known.Name;
        }

        return referrer.HostNameType == UriHostNameType.Dns && host.Length <= HostMaximumLength
            ? host.StartsWith(WorldWideWebPrefix, StringComparison.Ordinal) ? host[WorldWideWebPrefix.Length..] : host
            : settings.HiddenAddressSource;
    }
}
