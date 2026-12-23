using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Data.AccountServices.InventoryRequests;

/// <summary>A Steam profile as a visitor names it: exactly one of the two is set.</summary>
/// <param name="SteamIdentifier">The 17 digit identifier.</param>
/// <param name="ProfileName">The name in a custom address, which Steam has to resolve.</param>
public sealed partial record SteamProfileReference(string? SteamIdentifier, string? ProfileName)
{
    /// <summary>
    /// Reads <c>steamcommunity.com/profiles/{17 digits}</c>, <c>steamcommunity.com/id/{name}</c>, both with or without scheme,
    /// <c>www</c> and anything behind the profile, or 17 digits alone; null for anything else.
    /// </summary>
    public static SteamProfileReference? Parse(string? text)
    {
        var trimmed = text?.Trim() ?? string.Empty;
        if (IdentifierPattern().IsMatch(trimmed))
        {
            return new SteamProfileReference(trimmed, null);
        }

        var match = AddressPattern().Match(trimmed);
        return !match.Success
            ? null
            : match.Groups["identifier"].Success
                ? new SteamProfileReference(match.Groups["identifier"].Value, null)
                : new SteamProfileReference(null, match.Groups["name"].Value);
    }

    [GeneratedRegex("^7656[0-9]{13}$", RegexOptions.CultureInvariant)]
    private static partial Regex IdentifierPattern();

    [GeneratedRegex(
        "^(https?://)?(www\\.)?steamcommunity\\.com/(profiles/(?<identifier>7656[0-9]{13})|id/(?<name>[A-Za-z0-9_-]{2,32}))([/?#].*)?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AddressPattern();
}
