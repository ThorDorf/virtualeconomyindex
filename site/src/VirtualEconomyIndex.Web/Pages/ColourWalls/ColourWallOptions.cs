using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.ColourWalls;

/// <summary>Which category of a game is a wall of colours. Section <c>ColourWalls</c>.</summary>
public sealed class ColourWallOptions
{
    public const string SectionName = "ColourWalls";

    /// <summary>With fewer swatches the wall is left out.</summary>
    [Range(1, 100)]
    public int MinimumItems { get; set; } = 8;

    /// <summary>The walls by the slug of the game. The texts are the keys "Heading.", "Lead." and "AllItemsText." followed by the slug.</summary>
    public IReadOnlyDictionary<string, ColourWallGameOptions> Games { get; set; } = new Dictionary<string, ColourWallGameOptions>(StringComparer.Ordinal);
}
