using System.Security.Cryptography;
using System.Text;

namespace VirtualEconomyIndex.Web.Features.HostingProbe;

/// <summary>
/// The owner key comparison of architecture section 4.1: <see cref="CryptographicOperations.FixedTimeEquals"/> on the
/// SHA-256 hashes of both values. No configured key means no supplied key is accepted.
/// </summary>
public static class OwnerKeyCheck
{
    /// <summary>The configuration key of the owner key (architecture section 8).</summary>
    public const string ConfigurationKey = "Owner:Key";

    /// <summary>The query parameter that carries the key.</summary>
    public const string QueryParameterName = "key";

    public static bool IsAccepted(string? suppliedKey, string? configuredKey)
    {
        if (string.IsNullOrEmpty(configuredKey) || string.IsNullOrEmpty(suppliedKey))
        {
            return false;
        }

        var suppliedHash = SHA256.HashData(Encoding.UTF8.GetBytes(suppliedKey));
        var configuredHash = SHA256.HashData(Encoding.UTF8.GetBytes(configuredKey));
        return CryptographicOperations.FixedTimeEquals(suppliedHash, configuredHash);
    }
}
