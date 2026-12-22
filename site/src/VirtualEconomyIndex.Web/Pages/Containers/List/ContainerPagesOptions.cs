using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Containers.List;

/// <summary>The <c>Pages:Containers</c> configuration section (task WEB-026).</summary>
public sealed class ContainerPagesOptions
{
    public const string SectionName = "Pages:Containers";

    /// <summary>The index shown above the case list.</summary>
    [Required]
    public string CaseIndexSlug { get; set; } = "cs2-case-index";

    /// <summary>The number of cases on one page.</summary>
    [Range(1, 100)]
    public int PageSize { get; set; } = 50;
}
