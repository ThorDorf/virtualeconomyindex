namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the ThemeSwitch style guide entry (convention C5 of the DES task file).</summary>
public static class ThemeSwitchFixtures
{
    /// <summary>One case of the entry: its name after <c>theme-switch--</c>, its heading and whether the menu is rendered open.</summary>
    /// <param name="Name">The case name.</param>
    /// <param name="Title">The heading of the case.</param>
    /// <param name="IsOpen">Whether the menu panel is open.</param>
    /// <param name="UsesChangePalette">Whether the case is also rendered with the blue and orange palette.</param>
    public sealed record ThemeSwitchCase(string Name, string Title, bool IsOpen, bool UsesChangePalette = false);

    /// <summary>
    /// The cases in page order. The component has no parameters: the pressed choice and the switch follow the theme and the
    /// palette of the page (the style guide runs each theme with its cookie), so the three open cases differ only by the
    /// page theme they are shot in.
    /// </summary>
    public static IReadOnlyList<ThemeSwitchCase> Cases { get; } =
    [
        new ThemeSwitchCase("closed", "Closed", IsOpen: false),
        new ThemeSwitchCase("open-dark", "Open, dark theme chosen", IsOpen: true),
        new ThemeSwitchCase("open-light", "Open, light theme chosen", IsOpen: true),
        new ThemeSwitchCase("open-system", "Open, match system chosen", IsOpen: true),
        new ThemeSwitchCase("palette-on", "Open, blue and orange for change switched on", IsOpen: true, UsesChangePalette: true),
    ];
}
