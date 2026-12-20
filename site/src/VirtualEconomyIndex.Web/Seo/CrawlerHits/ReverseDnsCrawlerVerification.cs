using System.Net;
using VirtualEconomyIndex.Web.Seo.Crawlers;

namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>
/// Reverse DNS verification: the host name of the address ends with one of the crawler's <c>HostNameSuffixes</c> and the
/// forward lookup of that host name returns the address.
/// </summary>
public sealed class ReverseDnsCrawlerVerification(ICrawlerDnsResolver resolver)
{
    public async Task<CrawlerVerificationAttempt> VerifyAsync(CrawlerDefinitionOptions definition, IPAddress address, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(address);

        try
        {
            var hostName = (await resolver.GetHostNameAsync(address, cancellationToken))?.TrimEnd('.');
            if (string.IsNullOrEmpty(hostName) || !definition.HostNameSuffixes.Any(suffix => EndsWithSuffix(hostName, suffix)))
            {
                return CrawlerVerificationAttempt.Rejected;
            }

            var addresses = await resolver.GetAddressesAsync(hostName, cancellationToken);
            return addresses.Any(candidate => Normalise(candidate).Equals(address))
                ? CrawlerVerificationAttempt.Verified
                : CrawlerVerificationAttempt.Rejected;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            return CrawlerVerificationAttempt.LookupFailed;
        }
    }

    /// <summary>True when the host name ends with the suffix on a label boundary (ordinal, ignoring case).</summary>
    public static bool EndsWithSuffix(string hostName, string suffix)
    {
        ArgumentNullException.ThrowIfNull(hostName);

        var trimmed = suffix?.Trim().TrimEnd('.') ?? string.Empty;
        if (trimmed.Length == 0 || trimmed == ".")
        {
            return false;
        }

        var dotted = trimmed.StartsWith('.') ? trimmed : "." + trimmed;
        return hostName.EndsWith(dotted, StringComparison.OrdinalIgnoreCase);
    }

    private static IPAddress Normalise(IPAddress address) =>
        address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
}
