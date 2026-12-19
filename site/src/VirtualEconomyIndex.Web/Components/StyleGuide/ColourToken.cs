namespace VirtualEconomyIndex.Web.Components.StyleGuide;

/// <summary>
/// One colour token read from the token files. <see cref="ChangePaletteDark"/> and <see cref="ChangePaletteLight"/> are set
/// only for the tokens that the blue-orange change palette reassigns.
/// </summary>
public sealed record ColourToken(
    string Name,
    ColourTokenGroup Group,
    ColourValue Dark,
    ColourValue Light,
    ColourValue? ChangePaletteDark,
    ColourValue? ChangePaletteLight);
