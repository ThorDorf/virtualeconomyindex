using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Web.Features.Accounts.Newsletter;

/// <summary>
/// The tokens of the links. The database holds only their hashes. The unsubscribe token follows from the address, so every email can
/// carry it without it being stored, and the link in an old email keeps working.
/// </summary>
public sealed class NewsletterTokens(IOptions<NewsletterOptions> options)
{
    private const int TokenBytes = 32;
    private const int MaximumTokenLength = 100;

    public static string Create() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenBytes));

    /// <summary>The hash to look for, or null when the text cannot be a token.</summary>
    public static string? HashOrNull(string? token) => token is { Length: > 0 and <= MaximumTokenLength } ? Hash(token) : null;

    public static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public string Unsubscribe(string normalizedEmail, NewsletterListName listName)
    {
        var secret = options.Value.UnsubscribeTokenSecret;
        return secret.Length == 0
            ? throw new InvalidOperationException("Newsletter:UnsubscribeTokenSecret is empty.")
            : Base64Url.EncodeToString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{normalizedEmail}:{listName}")));
    }
}
