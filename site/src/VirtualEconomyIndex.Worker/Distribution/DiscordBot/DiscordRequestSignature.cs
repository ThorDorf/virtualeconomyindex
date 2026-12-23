using System.Globalization;
using NSec.Cryptography;

namespace VirtualEconomyIndex.Worker.Distribution.DiscordBot;

/// <summary>Checks that a request comes from Discord: Ed25519 over the timestamp header followed by the body.</summary>
internal static class DiscordRequestSignature
{
    public const string SignatureHeader = "X-Signature-Ed25519";
    public const string TimestampHeader = "X-Signature-Timestamp";

    public static bool IsValid(string publicKey, string signature, string timestamp, ReadOnlySpan<byte> body, DateTimeOffset now, TimeSpan maximumAge)
    {
        if (!long.TryParse(timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
            || Math.Abs(now.ToUnixTimeSeconds() - seconds) > maximumAge.TotalSeconds
            || !TryDecode(publicKey, out var keyBytes)
            || !TryDecode(signature, out var signatureBytes)
            || !PublicKey.TryImport(SignatureAlgorithm.Ed25519, keyBytes, KeyBlobFormat.RawPublicKey, out var key))
        {
            return false;
        }

        // The timestamp holds digits only, so each character is one byte.
        var message = new byte[timestamp.Length + body.Length];
        for (var index = 0; index < timestamp.Length; index++)
        {
            message[index] = (byte)timestamp[index];
        }

        body.CopyTo(message.AsSpan(timestamp.Length));
        return SignatureAlgorithm.Ed25519.Verify(key!, message, signatureBytes);
    }

    private static bool TryDecode(string text, out byte[] bytes)
    {
        try
        {
            bytes = Convert.FromHexString(text);
            return true;
        }
        catch (FormatException)
        {
            bytes = [];
            return false;
        }
    }
}
