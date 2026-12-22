using System.Globalization;
using System.Text;
using NSec.Cryptography;

namespace VirtualEconomyIndex.Ingestion.Connectors.DMarket;

/// <summary>Signs a request the way DMarket documents it: Ed25519 over method, path with query, body and Unix time.</summary>
internal static class DMarketRequestSigner
{
    public const string SignaturePrefix = "dmar ed25519 ";

    private const int SeedLength = 32;

    /// <summary>The value of <c>X-Request-Sign</c>. DMarket hands out the secret as 64 bytes, the seed followed by the public key; only the seed signs.</summary>
    public static string Sign(string method, string pathAndQuery, string body, long unixSeconds, string secretKeyHexadecimal)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(secretKeyHexadecimal);

        ReadOnlySpan<byte> secret = DecodeSecret(secretKeyHexadecimal);
        using Key key = Key.Import(SignatureAlgorithm.Ed25519, secret[..SeedLength], KeyBlobFormat.RawPrivateKey);
        string message = string.Create(CultureInfo.InvariantCulture, $"{method}{pathAndQuery}{body}{unixSeconds}");
        return SignaturePrefix + Convert.ToHexStringLower(SignatureAlgorithm.Ed25519.Sign(key, Encoding.UTF8.GetBytes(message)));
    }

    /// <summary>The exceptions say what is wrong with the secret and never hold it.</summary>
    private static byte[] DecodeSecret(string secretKeyHexadecimal)
    {
        byte[] secret;
        try
        {
            secret = Convert.FromHexString(secretKeyHexadecimal.Trim());
        }
        catch (FormatException)
        {
            throw new InvalidOperationException("The DMarket secret key is not hexadecimal text.");
        }

        return secret.Length is SeedLength or (2 * SeedLength)
            ? secret
            : throw new InvalidOperationException("The DMarket secret key must be 32 or 64 bytes.");
    }
}
