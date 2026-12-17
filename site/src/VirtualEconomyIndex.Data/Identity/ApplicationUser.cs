using Microsoft.AspNetCore.Identity;

namespace VirtualEconomyIndex.Data.Identity;

/// <summary>
/// The ASP.NET Core Identity user of table <c>users</c> (data model section 2.5), with <see cref="long"/> keys and the
/// columns the site adds. The password, telephone and two-factor columns of Identity exist and stay unused (TECH-11).
/// </summary>
public sealed class ApplicationUser : IdentityUser<long>
{
    public string DisplayName { get; set; } = string.Empty;

    public string PreferredCurrencyCode { get; set; } = string.Empty;

    public DateTime? LastSignedInAtUtc { get; set; }

    public DateTime? MarketingConsentAtUtc { get; set; }

    /// <summary>Time zone database name, for example <c>Europe/Copenhagen</c>; null means Coordinated Universal Time.</summary>
    public string? TimeZoneName { get; set; }

    /// <summary>Start of the quiet hours in the user's time zone; both quiet-hours values null means no quiet hours.</summary>
    public TimeOnly? QuietHoursStartLocal { get; set; }

    /// <summary>End of the quiet hours in the user's time zone; held notifications are sent at this time.</summary>
    public TimeOnly? QuietHoursEndLocal { get; set; }

    /// <summary>Set by <c>InactiveAccountDeletionJob</c>, cleared at the next sign-in.</summary>
    public DateTime? InactivityWarningSentAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
