using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace VirtualEconomyIndex.Worker.Distribution.Channels.X;

/// <summary>
/// The <c>Authorization</c> header of OAuth 1.0a with HMAC-SHA1 (RFC 5849 section 3.4), which X asks for. Only the address
/// and the OAuth values are signed, because the bodies here are JSON and multipart.
/// </summary>
internal static class OAuthRequestSigner
{
    public static string CreateHeader(HttpMethod method, Uri address, XChannelOptions keys, string nonce, DateTimeOffset now)
    {
        var values = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["oauth_consumer_key"] = keys.ConsumerKey,
            ["oauth_nonce"] = nonce,
            ["oauth_signature_method"] = "HMAC-SHA1",
            ["oauth_timestamp"] = now.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
            ["oauth_token"] = keys.AccessToken,
            ["oauth_version"] = "1.0",
        };
        var parameters = string.Join('&', values.Select(value => $"{Uri.EscapeDataString(value.Key)}={Uri.EscapeDataString(value.Value)}"));
        var signed = $"{method.Method}&{Uri.EscapeDataString(address.GetLeftPart(UriPartial.Path))}&{Uri.EscapeDataString(parameters)}";
        var key = $"{Uri.EscapeDataString(keys.ConsumerSecret)}&{Uri.EscapeDataString(keys.AccessTokenSecret)}";
#pragma warning disable CA5350 // OAuth 1.0a prescribes HMAC-SHA1.
        values["oauth_signature"] = Convert.ToBase64String(HMACSHA1.HashData(Encoding.ASCII.GetBytes(key), Encoding.ASCII.GetBytes(signed)));
#pragma warning restore CA5350
        return "OAuth " + string.Join(", ", values.Select(value => $"{Uri.EscapeDataString(value.Key)}=\"{Uri.EscapeDataString(value.Value)}\""));
    }
}
