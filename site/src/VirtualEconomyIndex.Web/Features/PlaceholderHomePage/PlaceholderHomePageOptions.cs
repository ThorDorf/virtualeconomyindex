using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.PlaceholderHomePage;

/// <summary>The <c>PlaceholderHomePage</c> configuration section, with its defaults in <c>Configuration/Web.PlaceholderHomePage.json</c>.</summary>
public sealed class PlaceholderHomePageOptions
{
    public const string SectionName = "PlaceholderHomePage";

    /// <summary>When false, <c>GET /</c> is not mapped by this feature.</summary>
    public bool Enabled { get; set; }

    [Required(AllowEmptyStrings = false)]
    public string Title { get; set; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string Message { get; set; } = string.Empty;
}
