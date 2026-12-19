using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

/// <summary>
/// SHA-256 of the client address plus a random salt (data model section 2.6, <c>address_hash</c>). The salt lives only in this
/// singleton's memory and is replaced with a new random one on the first hash after 00:00 Coordinated Universal Time, so hashes can be
/// compared within one day and never across days. Neither the salt nor the address is stored or logged.
/// </summary>
public sealed class DailySaltedAddressHasher(TimeProvider timeProvider)
{
    public const int SaltLengthBytes = 32;

    private readonly Lock saltLock = new();
    private byte[] salt = [];
    private DateOnly saltDate = DateOnly.MinValue;

    /// <summary>Sixty-four lower-case hexadecimal characters.</summary>
    public string Hash(IPAddress? address)
    {
        var normalised = address is { IsIPv4MappedToIPv6: true } ? address.MapToIPv4() : address;
        var addressBytes = Encoding.UTF8.GetBytes(normalised?.ToString() ?? string.Empty);
        var currentSalt = CurrentSalt();

        var input = new byte[addressBytes.Length + currentSalt.Length];
        addressBytes.CopyTo(input, 0);
        currentSalt.CopyTo(input, addressBytes.Length);
        return Convert.ToHexStringLower(SHA256.HashData(input));
    }

    private byte[] CurrentSalt()
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        lock (saltLock)
        {
            if (saltDate != today)
            {
                salt = RandomNumberGenerator.GetBytes(SaltLengthBytes);
                saltDate = today;
            }

            return salt;
        }
    }
}
