namespace VirtualEconomyIndex.Web.Pages.ColourWalls;

/// <summary>The wall of one game.</summary>
public sealed class ColourWallGameOptions
{
    /// <summary>The path of the category whose items have colours, such as "dyes".</summary>
    public string CategoryPath { get; set; } = string.Empty;

    /// <summary>What every name starts with and a swatch leaves out, such as "General-purpose ".</summary>
    public string NamePrefix { get; set; } = string.Empty;

    /// <summary>What every name ends with and a swatch leaves out, such as " Dye".</summary>
    public string NameSuffix { get; set; } = string.Empty;
}
