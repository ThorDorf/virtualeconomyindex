using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Statistics.Topic;

/// <summary>Configuration section <c>Pages:Statistics</c>.</summary>
public sealed class StatisticsPageOptions
{
    public const string SectionName = "Pages:Statistics";

    /// <summary>The topic the footer link "Statistics" leads to; there is no list page of all topics.</summary>
    [Required]
    public string FooterTopicSlug { get; set; } = string.Empty;
}
