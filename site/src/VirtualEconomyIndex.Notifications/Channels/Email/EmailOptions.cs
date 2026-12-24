using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Notifications.Channels.Email;

/// <summary>The <c>Email</c> configuration section (decision PROD-9).</summary>
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    /// <summary><c>Resend</c>, or <c>Log</c>, which sends nothing and keeps the last messages in memory.</summary>
    public EmailProvider Provider { get; set; } = EmailProvider.Log;

    [Required]
    [EmailAddress]
    public string FromAddress { get; set; } = string.Empty;

    /// <summary>The sender of email that somebody subscribed to, apart from sign-in links and alerts.</summary>
    [Required]
    [EmailAddress]
    public string MarketingFromAddress { get; set; } = string.Empty;

    [Required]
    public string FromName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string ReplyToAddress { get; set; } = string.Empty;

    [Range(1, 60)]
    public int TimeoutSeconds { get; set; } = 10;

    public ResendOptions Resend { get; set; } = new();
}
