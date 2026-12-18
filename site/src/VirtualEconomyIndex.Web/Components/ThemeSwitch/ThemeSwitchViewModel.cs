namespace VirtualEconomyIndex.Web.Components.ThemeSwitch;

/// <summary>The interface text the ThemeSwitch markup is written from, resolved by <see cref="ThemeSwitchViewComponent"/>.</summary>
/// <param name="TriggerLabel">The accessible name of the icon button that opens the menu.</param>
/// <param name="DarkLabel">The label of the dark theme choice.</param>
/// <param name="LightLabel">The label of the light theme choice.</param>
/// <param name="MatchSystemLabel">The label of the choice that follows the device setting.</param>
/// <param name="ChangePaletteLabel">The label of the colour-blind palette switch.</param>
public sealed record ThemeSwitchViewModel(
    string TriggerLabel,
    string DarkLabel,
    string LightLabel,
    string MatchSystemLabel,
    string ChangePaletteLabel);
