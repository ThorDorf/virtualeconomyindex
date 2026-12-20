using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.HostingProbe;

namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>
/// The <c>owner-key</c> cookie of architecture section 9.7: an HMAC of the owner key, never the key itself. The cookie is
/// valid only for the key that made it, so changing <c>Owner:Key</c> signs the owner out everywhere.
/// </summary>
public sealed class OwnerKeyCookie(IOptions<OwnerStatusOptions> options)
{
    /// <summary>The message that the key signs; it separates this cookie from any other use of the key.</summary>
    private const string SignedMessage = "owner-status-cookie-v1";

    /// <summary>The cookie value for <paramref name="ownerKey"/>, Base64 URL encoded.</summary>
    public static string CreateValue(string ownerKey)
    {
        ArgumentException.ThrowIfNullOrEmpty(ownerKey);

        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(ownerKey), Encoding.UTF8.GetBytes(SignedMessage));
        return WebEncoders.Base64UrlEncode(hash);
    }

    /// <summary>True when <paramref name="cookieValue"/> is the cookie value of the configured key. No configured key accepts nothing.</summary>
    public bool IsValid(string? cookieValue)
    {
        var ownerKey = options.Value.Key;
        if (string.IsNullOrEmpty(ownerKey) || string.IsNullOrEmpty(cookieValue))
        {
            return false;
        }

        // The comparison runs over fixed-length hashes of both values, so neither length nor content leaks through timing.
        var expected = SHA256.HashData(Encoding.UTF8.GetBytes(CreateValue(ownerKey)));
        var supplied = SHA256.HashData(Encoding.UTF8.GetBytes(cookieValue));
        return CryptographicOperations.FixedTimeEquals(expected, supplied);
    }

    /// <summary>True when <paramref name="suppliedKey"/> equals the configured key (constant time).</summary>
    public bool IsKeyAccepted(string? suppliedKey) => OwnerKeyCheck.IsAccepted(suppliedKey, options.Value.Key);
}
