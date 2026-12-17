using System.Security.Cryptography;
using System.Text;

namespace VirtualEconomyIndex.Worker.Scheduling.Hosting;

/// <summary>
/// The owner key check of <c>/jobs/run</c> (architecture section 4.1 step 1): <see cref="CryptographicOperations.FixedTimeEquals"/>
/// on the SHA-256 hashes of both values. No configured key means no supplied key is accepted. The Worker project cannot
/// reference the Web project's own check, so the rule is repeated here.
/// </summary>
public static class OwnerKeyComparison
{
    /// <summary>The configuration key of the owner key (architecture section 8).</summary>
    public const string ConfigurationKey = "Owner:Key";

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
