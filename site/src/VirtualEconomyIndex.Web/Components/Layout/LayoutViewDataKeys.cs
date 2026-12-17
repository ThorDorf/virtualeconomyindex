namespace VirtualEconomyIndex.Web.Components.Layout;

/// <summary>The view data keys the shared layout and its partials read (design document section 3.4).</summary>
public static class LayoutViewDataKeys
{
    /// <summary>The page title, without the site suffix.</summary>
    public const string Title = "Title";

    /// <summary>The page type, used to decide which advertising slots a page shows.</summary>
    public const string PageType = "PageType";

    /// <summary>The content of the robots meta element, for pages that do not carry page metadata.</summary>
    public const string RobotsDirective = "RobotsDirective";

    /// <summary>The slug of the game the page belongs to, for example <c>cs2</c>.</summary>
    public const string CurrentGameSlug = "CurrentGameSlug";

    /// <summary><c>true</c> on pages that never show advertising (account, pricing, legal, style guide).</summary>
    public const string HideAdvertising = "HideAdvertising";
}
