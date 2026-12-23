using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Accounts;

/// <summary>The <c>Accounts</c> configuration section, with its defaults in <c>Configuration/Web.Accounts.json</c>.</summary>
public sealed class AccountsOptions
{
    public const string SectionName = "Accounts";

    /// <summary>The switch of all account pages.</summary>
    public const string FeatureKey = "Features:Accounts";

    [Range(1, 1440)]
    public int SignInLinkExpiryMinutes { get; set; }

    /// <summary>A session ends this many days after the last visit.</summary>
    [Range(1, 365)]
    public int SessionDays { get; set; }

    /// <summary>How long a session that was ended on another device can still work.</summary>
    [Range(1, 1440)]
    public int SecurityStampCheckMinutes { get; set; }

    /// <summary>How recent the sign-in must be to delete the account.</summary>
    [Range(1, 1440)]
    public int FreshSignInMinutes { get; set; }
}
