using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Terms;

/// <summary>The footer entry "Glossary" under the learn column (task WEB-042, navigation table of <c>docs/tasks/WEB-pages.md</c>).</summary>
public sealed class GlossaryNavigationEntryProvider : INavigationEntryProvider
{
    /// <summary>The order of the entry inside its footer column.</summary>
    public const int FooterOrder = 20;

    private const string FooterLabelResourceKey = "FooterGlossary";

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<NavigationEntry> entries =
        [
            new NavigationEntry(
                NavigationArea.Footer,
                FooterLabelResourceKey,
                typeof(GlossaryNavigationEntryProvider),
                GlossaryPaths.Hub,
                FooterOrder,
                GlossaryPaths.LearnHub),
        ];
        return ValueTask.FromResult(entries);
    }
}
