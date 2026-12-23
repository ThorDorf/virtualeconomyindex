namespace VirtualEconomyIndex.Web.Components.Navigation;

/// <summary>Where a <see cref="NavigationEntry"/> is shown.</summary>
public enum NavigationArea
{
    /// <summary>The pages that belong to no game, in the bar.</summary>
    Header,

    /// <summary>The start pages of the released games.</summary>
    HeaderGameMenu,

    /// <summary>The pages of one game, in the bar while a page of that game is open. The parent path is the start page of the game.</summary>
    Game,

    /// <summary>The columns of the footer, the same on every page: no page of one game belongs here.</summary>
    Footer,
    AccountMenu,
}
