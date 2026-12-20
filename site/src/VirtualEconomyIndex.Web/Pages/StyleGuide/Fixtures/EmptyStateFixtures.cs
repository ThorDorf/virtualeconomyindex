namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Sample text for the empty state style guide examples. Fixed values only.</summary>
public static class EmptyStateFixtures
{
    /// <summary>A short title, as a list of items would show it.</summary>
    public const string Title = "No items yet";

    /// <summary>A short sentence that says why the list is empty and what to do.</summary>
    public const string Text = "Open any item and select Watch to follow its price here.";

    /// <summary>The label of the action button.</summary>
    public const string ActionText = "Browse items";

    /// <summary>The target of the action button.</summary>
    public const string ActionUrl = "/cs2/";

    /// <summary>The longest realistic sentence: several lines at the narrow width.</summary>
    public const string LongText =
        "No price history is available for this item in the period you chose. Prices are recorded from each marketplace " +
        "at intervals, so a new item or a very short period can have no entries yet. Choose a longer period or check again later.";
}
