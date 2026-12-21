using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Learn.Articles;

/// <summary>The <c>Learn</c> configuration section; the default is the value of task WEB-041 step 4.</summary>
public sealed class LearnOptions
{
    public const string SectionName = "Learn";

    /// <summary>The number of articles on one page of the hub.</summary>
    [Range(1, 100)]
    public int HubPageSize { get; set; } = 20;
}
