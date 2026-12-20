using System.Net;
using VirtualEconomyIndex.Web.Seo.CrawlerHits;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlerHits;

/// <summary>Answers lookups from tables; an address in <see cref="FailingAddresses"/> throws as a lookup error.</summary>
public sealed class FakeCrawlerDnsResolver : ICrawlerDnsResolver
{
    public Dictionary<IPAddress, string> HostNames { get; } = [];

    public Dictionary<string, IReadOnlyList<IPAddress>> Addresses { get; } = new(StringComparer.OrdinalIgnoreCase);

    public HashSet<IPAddress> FailingAddresses { get; } = [];

    public int ReverseLookupCount { get; private set; }

    public int ForwardLookupCount { get; private set; }

    public int LookupCount => ReverseLookupCount + ForwardLookupCount;

    public void AddCrawler(IPAddress address, string hostName)
    {
        HostNames[address] = hostName;
        Addresses[hostName] = [address];
    }

    public Task<string?> GetHostNameAsync(IPAddress address, CancellationToken cancellationToken)
    {
        ReverseLookupCount++;
        if (FailingAddresses.Contains(address))
        {
            throw new TimeoutException("The lookup timed out.");
        }

        return Task.FromResult(HostNames.TryGetValue(address, out var hostName) ? hostName : null);
    }

    public Task<IReadOnlyList<IPAddress>> GetAddressesAsync(string hostName, CancellationToken cancellationToken)
    {
        ForwardLookupCount++;
        return Task.FromResult(Addresses.TryGetValue(hostName, out var addresses) ? addresses : (IReadOnlyList<IPAddress>)[]);
    }
}
