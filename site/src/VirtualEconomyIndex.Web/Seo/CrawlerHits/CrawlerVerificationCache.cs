using System.Net;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>
/// Verification results by crawler name and a SHA-256 hash of the address salted with 32 random bytes chosen at
/// construction, kept <c>CrawlerLogs:Recorder:VerificationCacheMinutes</c>, at most
/// <c>CrawlerLogs:Recorder:MaximumCachedAddresses</c> entries; at the limit the oldest entry is evicted. The address
/// itself is never kept.
/// </summary>
public sealed class CrawlerVerificationCache
{
    private const int SaltLength = 32;

    private readonly IOptions<CrawlerHitRecorderOptions> options;
    private readonly TimeProvider timeProvider;
    private readonly byte[] salt = RandomNumberGenerator.GetBytes(SaltLength);
    private readonly Dictionary<(string CrawlerName, string AddressHash), LinkedListNode<CachedResult>> entries = [];
    private readonly LinkedList<CachedResult> insertionOrder = new();
    private readonly Lock gate = new();

    public CrawlerVerificationCache(IOptions<CrawlerHitRecorderOptions> options, TimeProvider timeProvider)
    {
        this.options = options;
        this.timeProvider = timeProvider;
    }

    /// <summary>The number of pairs held now, expired ones included until they are next read or evicted.</summary>
    public int Count
    {
        get
        {
            lock (gate)
            {
                return entries.Count;
            }
        }
    }

    public bool TryGet(string crawlerName, IPAddress address, out CrawlerVerificationResult result)
    {
        var key = (crawlerName, Hash(address));
        lock (gate)
        {
            if (entries.TryGetValue(key, out var node))
            {
                if (timeProvider.GetUtcNow() < node.Value.ExpiresAtUtc)
                {
                    result = node.Value.Result;
                    return true;
                }

                insertionOrder.Remove(node);
                entries.Remove(key);
            }
        }

        result = default;
        return false;
    }

    public void Set(string crawlerName, IPAddress address, CrawlerVerificationResult result)
    {
        var key = (crawlerName, Hash(address));
        var expiresAtUtc = timeProvider.GetUtcNow().AddMinutes(options.Value.VerificationCacheMinutes);
        lock (gate)
        {
            if (entries.Remove(key, out var existing))
            {
                insertionOrder.Remove(existing);
            }

            while (entries.Count >= options.Value.MaximumCachedAddresses && insertionOrder.First is { } oldest)
            {
                insertionOrder.RemoveFirst();
                entries.Remove(oldest.Value.Key);
            }

            entries[key] = insertionOrder.AddLast(new CachedResult(key, result, expiresAtUtc));
        }
    }

    private string Hash(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);

        var addressBytes = address.GetAddressBytes();
        var input = new byte[salt.Length + addressBytes.Length];
        salt.CopyTo(input, 0);
        addressBytes.CopyTo(input, salt.Length);
        return Convert.ToHexString(SHA256.HashData(input));
    }

    private sealed record CachedResult((string CrawlerName, string AddressHash) Key, CrawlerVerificationResult Result, DateTimeOffset ExpiresAtUtc);
}
