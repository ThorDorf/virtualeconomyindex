using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Accounts.Newsletter;

/// <summary>The <c>Newsletter</c> section: the weekly email and the sign-up for it.</summary>
public sealed class NewsletterOptions
{
    public const string SectionName = "Newsletter";

    public const string FeatureKey = "Features:Newsletter";

    /// <summary>The same key deletes unconfirmed rows in <c>DataRetentionJob</c>.</summary>
    [Range(1, 720)]
    public int ConfirmationExpiryHours { get; set; }

    /// <summary>Stored with every sign-up: which wording the reader agreed to.</summary>
    [Required(AllowEmptyStrings = false)]
    [MaxLength(32)]
    public string ConsentTextVersion { get; set; } = string.Empty;

    /// <summary>The key of the unsubscribe links. A secret; when it changes, the links in old emails stop working.</summary>
    public string UnsubscribeTokenSecret { get; set; } = string.Empty;

    public DayOfWeek DayOfWeek { get; set; }

    public TimeOnly WriteAtUtc { get; set; }

    public TimeOnly SendAtUtc { get; set; }

    /// <summary>True: an email waits on <c>/owner/weekly-email/</c> until the owner says yes.</summary>
    public bool RequireApproval { get; set; } = true;

    /// <summary>An email without a yes this long after the time to send is not sent at all, because its prices are old.</summary>
    [Range(1, 4320)]
    public int ApprovalGraceMinutes { get; set; }

    [Range(1, 10)]
    public int MovesPerDirection { get; set; }

    [Range(1, 10)]
    public int WatchlistItems { get; set; }

    [Range(1, 10)]
    public int Indexes { get; set; }

    /// <summary>A smaller move is no news.</summary>
    [Range(0.1, 100)]
    public decimal MinimumChangePercent { get; set; }

    /// <summary>A larger move is more often a fault in the data than news.</summary>
    [Range(1, 1000)]
    public decimal MaximumChangePercent { get; set; }

    [Range(1, 72)]
    public int MaximumPriceAgeHours { get; set; }

    [Range(1, 1000)]
    public int ReadersPerStep { get; set; }

    /// <summary>The weekly email needs the account pages, which hold its sign-up and its unsubscribe page.</summary>
    public static bool IsOn(IConfiguration configuration) =>
        configuration.GetValue<bool>(FeatureKey) && configuration.GetValue<bool>(AccountsOptions.FeatureKey);
}
