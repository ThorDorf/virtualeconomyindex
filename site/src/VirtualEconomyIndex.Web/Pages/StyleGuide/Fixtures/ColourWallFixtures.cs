using VirtualEconomyIndex.Web.Components.ColourWall;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Sample data for the ColourWall example.</summary>
public static class ColourWallFixtures
{
    public static ColourWallContent Dyes { get; } = new(
        "What does a colour cost?",
        [
            new("Jet Black", "#", 409_998m, "409,998 gil", new ItemColour("#1e1e1e")),
            new("Pure White", "#", 380_051m, "380,051 gil", new ItemColour("#f9f8f4")),
            new("Metallic Blue", "#", 192m, "192 gil", new ItemColour("#5052d9", IsMetallic: true)),
            new("Metallic Red", "#", 1_589m, "1,589 gil", new ItemColour("#b61d4b", IsMetallic: true)),
            new("Pastel Green", "#", 169m, "169 gil", new ItemColour("#bacfaa")),
        ],
        "Jet Black costs 409,998 gil. Pastel Green costs 169 gil.",
        "All dyes",
        "#");
}
