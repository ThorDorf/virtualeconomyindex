using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Learn.Articles;

/// <summary>Settings of the article pages, section <c>Learn</c>.</summary>
public sealed class LearnOptions
{
    public const string SectionName = "Learn";

    /// <summary>An article with fewer words shows no list of its contents.</summary>
    [Range(0, 100_000)]
    public int ContentsMinimumWords { get; set; }
}
