using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob;

/// <summary>
/// The one key of the <c>Newsletter</c> section that retention reads: an unconfirmed subscription is deleted after
/// <c>Newsletter:ConfirmationExpiryHours</c> (data model section 2.5). The same key and value are used by the newsletter feature.
/// </summary>
public sealed class NewsletterConfirmationOptions
{
    public const string SectionName = "Newsletter";

    [Range(1, int.MaxValue)]
    public int ConfirmationExpiryHours { get; set; } = 72;
}
