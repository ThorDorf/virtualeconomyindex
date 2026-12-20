using System.Net.Mail;

namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>A checked sign-up: the normalised address, the experiment and arm, the ticked choices and the page type.</summary>
public sealed record SignUpRequest(string ExperimentKey, string ArmKey, string NormalizedEmail, string? ChoiceKeys, string PageType)
{
    public const int MaximumEmailLength = 256;
    public const int MaximumChoiceKeysLength = 200;
    public const int MaximumPageTypeLength = 32;

    /// <summary>The address trimmed and in lower case, or null when it is not one email address of at most 256 characters.</summary>
    public static string? NormalizeEmail(string? value)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > MaximumEmailLength || trimmed.Contains(' ', StringComparison.Ordinal))
        {
            return null;
        }

        if (!MailAddress.TryCreate(trimmed, out var address)
            || !string.Equals(address.Address, trimmed, StringComparison.Ordinal)
            || !address.Host.Contains('.', StringComparison.Ordinal))
        {
            return null;
        }

        return trimmed.ToLowerInvariant();
    }
}
