using System.Net.Mail;

namespace VirtualEconomyIndex.Web.Features.Accounts.SignIn;

/// <summary>Reads an email address that a visitor typed.</summary>
public static class EmailAddressText
{
    private const int MaximumLength = 254;

    /// <summary>
    /// The address in lower case without spaces around it. It is stored and compared in this form only. Letters outside ASCII
    /// are refused: the database takes é for e, so such an address could open the account of another one.
    /// </summary>
    public static bool TryRead(string? text, out string address)
    {
        address = (text ?? string.Empty).Trim().ToLowerInvariant();
        return address.Length is > 0 and <= MaximumLength
            && !address.Any(character => !char.IsAscii(character) || char.IsWhiteSpace(character) || char.IsControl(character) || character is ',' or ';' or '<' or '>' or '"')
            && MailAddress.TryCreate(address, out var parsed)
            && parsed.Address == address
            && parsed.Host.Contains('.', StringComparison.Ordinal)
            && !parsed.Host.EndsWith('.');
    }
}
