using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Components.TagHelpers;

namespace VirtualEconomyIndex.Web.Pages.Learn.Articles;

/// <summary>The header entry "Articles" and the footer entry "Articles" (task WEB-041, navigation table of <c>docs/tasks/WEB-pages.md</c>).</summary>
public sealed class LearnNavigationEntryProvider : INavigationEntryProvider
{
    /// <summary>The order of "Articles" in the header.</summary>
    public const int HeaderOrder = 60;

    /// <summary>The order of "Articles" in its footer column, before the glossary.</summary>
    public const int FooterOrder = 10;

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<NavigationEntry> entries =
        [
            new NavigationEntry(NavigationArea.Header, "HeaderLearn", typeof(LearnNavigationEntryProvider), LearnPaths.Hub, HeaderOrder, null) { Icon = IconNames.BookOpen },
            new NavigationEntry(NavigationArea.Footer, "FooterArticles", typeof(LearnNavigationEntryProvider), LearnPaths.Hub, FooterOrder, LearnPaths.Hub),
        ];
        return ValueTask.FromResult(entries);
    }
}
