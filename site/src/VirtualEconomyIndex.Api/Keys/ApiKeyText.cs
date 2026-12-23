using System.Buffers;
using System.Security.Cryptography;
using System.Text;

namespace VirtualEconomyIndex.Api.Keys;

/// <summary>The text of a key: <c>vei_</c> and 40 letters and digits. Only its hash is ever stored.</summary>
public static class ApiKeyText
{
    /// <summary>The first characters, which the account page shows so that the owner recognises the key.</summary>
    public const int VisibleLength = 12;

    private const string Marker = "vei_";
    private const int RandomLength = 40;
    private const string Characters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

    private static readonly SearchValues<char> Allowed = SearchValues.Create(Characters);

    public static string Create() => Marker + RandomNumberGenerator.GetString(Characters, RandomLength);

    public static bool IsWellFormed(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Length == Marker.Length + RandomLength
            && text.StartsWith(Marker, StringComparison.Ordinal)
            && !text.AsSpan(Marker.Length).ContainsAnyExcept(Allowed);
    }

    public static string Hash(string key) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
}
