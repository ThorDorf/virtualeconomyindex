using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Learn.Articles;

/// <summary>Settings of the article pages, section <c>Learn</c>.</summary>
public sealed class LearnOptions
{
    public const string SectionName = "Learn";

    /// <summary>An article with fewer words shows no list of its contents.</summary>
    [Range(0, 100_000)]
    public int ContentsMinimumWords { get; set; }

    /// <summary>
    /// The beginnings of article slugs that are read as a source note and not for pleasure, such as how the prices of a game are
    /// measured. They keep their address and the links to them, but <c>/learn/</c> and "Read next" leave them out.
    /// </summary>
    public IReadOnlyList<string> UnlistedSlugBeginnings { get; set; } = [];

    /// <summary>Articles that were merged into another page, as slug and new path. The old address leads there for good.</summary>
    public IReadOnlyDictionary<string, string> MovedArticles { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Whether the article at this path is offered to somebody who looks for something to read.</summary>
    public bool IsListed(string urlPath) => !UnlistedSlugBeginnings.Any(beginning => urlPath.StartsWith(LearnPaths.Hub + beginning, StringComparison.Ordinal));

    /// <summary>The slugs of the articles that open <c>/learn/</c>, the best one first. All others follow, newest first.</summary>
    public IReadOnlyList<string> FirstSlugs { get; set; } = [];

    /// <summary>The place of the article among <see cref="FirstSlugs"/>, or behind them all.</summary>
    public int PlaceOf(string urlPath)
    {
        var place = FirstSlugs.ToList().FindIndex(slug => urlPath == $"{LearnPaths.Hub}{slug}/");
        return place < 0 ? FirstSlugs.Count : place;
    }
}
