using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Analytics.MorningEmail;

/// <summary>The <c>Analytics:MorningEmail</c> section: the short email to the owner with the visitors of the day before.</summary>
public sealed class MorningEmailOptions
{
    public const string SectionName = "Analytics:MorningEmail";

    public TimeOnly SendAtUtc { get; set; }

    /// <summary>For so long a second press on the send button sends nothing.</summary>
    [Range(1, 1440)]
    public int RepeatAfterMinutes { get; set; }

    /// <summary>The most rows of one list.</summary>
    [Range(1, 100)]
    public int Rows { get; set; }

    /// <summary>
    /// Where the owner's address is kept, below the site's own folder. It is private, so it is in no file of the repository;
    /// the owner enters it on <c>/owner/visitors/</c>.
    /// </summary>
    [Required(AllowEmptyStrings = false)]
    public string AddressFile { get; set; } = string.Empty;
}
