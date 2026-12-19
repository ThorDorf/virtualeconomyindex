using System.Net;

namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>The name lookups of reverse DNS verification.</summary>
public interface ICrawlerDnsResolver
{
    /// <summary>Returns the host name of the address, or null when it has none. Throws on a lookup error or timeout.</summary>
    Task<string?> GetHostNameAsync(IPAddress address, CancellationToken cancellationToken);

    /// <summary>Returns the addresses of the host name, empty when it has none. Throws on a lookup error or timeout.</summary>
    Task<IReadOnlyList<IPAddress>> GetAddressesAsync(string hostName, CancellationToken cancellationToken);
}
