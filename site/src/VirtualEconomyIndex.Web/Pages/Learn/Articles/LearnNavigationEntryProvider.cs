using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Learn.Articles;

/// <summary>The header entry "Learn" and the footer entry "Articles" (task WEB-041, navigation table of <c>docs/tasks/WEB-pages.md</c>).</summary>
public sealed class LearnNavigationEntryProvider : INavigationEntryProvider
{
    /// <summary>The order of "Learn" in the header, from the navigation table.</summary>
    public const int HeaderOrder = 60;

    /// <summary>The order of "Articles" in its footer column, before the glossary.</summary>
    public const int FooterOrder = 10;

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<NavigationEntry> entries =
        [
            new NavigationEntry(NavigationArea.Header, "HeaderLearn", typeof(LearnNavigationEntryProvider), LearnPaths.Hub, HeaderOrder, null),
            new NavigationEntry(NavigationArea.Footer, "FooterArticles", typeof(LearnNavigationEntryProvider), LearnPaths.Hub, FooterOrder, LearnPaths.Hub),
        ];
        return ValueTask.FromResult(entries);
    }
}
