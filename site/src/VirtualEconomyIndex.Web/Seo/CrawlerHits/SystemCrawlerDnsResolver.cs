using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>
/// <see cref="ICrawlerDnsResolver"/> on <see cref="Dns"/>, each lookup limited to <c>CrawlerLogs:Recorder:DnsTimeoutSeconds</c>.
/// </summary>
public sealed class SystemCrawlerDnsResolver(IOptions<CrawlerHitRecorderOptions> options, TimeProvider timeProvider) : ICrawlerDnsResolver
{
    public async Task<string?> GetHostNameAsync(IPAddress address, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(address);

        IPHostEntry entry;
        try
        {
            entry = await Dns.GetHostEntryAsync(address.ToString(), cancellationToken).WaitAsync(Timeout, timeProvider, cancellationToken);
        }
        catch (SocketException exception) when (IsNoAnswer(exception))
        {
            return null;
        }

        var hostName = entry.HostName;
        return string.IsNullOrEmpty(hostName) || IPAddress.TryParse(hostName, out _) ? null : hostName;
    }

    public async Task<IReadOnlyList<IPAddress>> GetAddressesAsync(string hostName, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(hostName);

        try
        {
            return await Dns.GetHostAddressesAsync(hostName, cancellationToken).WaitAsync(Timeout, timeProvider, cancellationToken);
        }
        catch (SocketException exception) when (IsNoAnswer(exception))
        {
            return [];
        }
    }

    private TimeSpan Timeout => TimeSpan.FromSeconds(options.Value.DnsTimeoutSeconds);

    private static bool IsNoAnswer(SocketException exception) =>
        exception.SocketErrorCode is SocketError.HostNotFound or SocketError.NoData;
}
