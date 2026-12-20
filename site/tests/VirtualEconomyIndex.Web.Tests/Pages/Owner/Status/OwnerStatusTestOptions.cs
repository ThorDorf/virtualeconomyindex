using VirtualEconomyIndex.Web.Pages.Owner.Status;

namespace VirtualEconomyIndex.Web.Tests.Pages.Owner.Status;

/// <summary>The thresholds of architecture section 9.7 as the shipped fragment <c>Web.OwnerStatus.json</c> sets them.</summary>
internal static class OwnerStatusTestOptions
{
    public const long DatabaseSizeLimitBytes = 2_147_483_648;

    public static OwnerStatusOptions Create(string? key = null) => new()
    {
        Key = key,
        CookieName = "owner-key",
        CookiePath = "/owner",
        CookieLifetimeDays = 30,
        JobRunCallWarningIntervals = 2,
        JobRunCallErrorIntervals = 3,
        JobWarningConsecutiveFailures = 2,
        JobErrorConsecutiveFailures = 3,
        JobPendingWarningMinutes = 60,
        ConnectorWarningIntervals = 3,
        ConnectorErrorIntervals = 12,
        FreshSummaryWindowMinutes = 360,
        FreshShareWarningPercent = 80,
        FreshShareErrorPercent = 50,
        DatabaseSizeLimitBytes = DatabaseSizeLimitBytes,
        DatabaseSizeWarningPercent = 70,
        DatabaseSizeErrorPercent = 85,
        WorkingSetWarningMegabytes = 400,
        WorkingSetErrorMegabytes = 600,
        LogRowLimit = 20,
        PageViewDays = 14,
        MessageMaximumLength = 1000,
        ExceptionTextMaximumLength = 4000,
    };
}
