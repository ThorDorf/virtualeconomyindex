using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Web.Components.ItemTint;

namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>The picture and the colour that stand for a game: a picture of a famous item.</summary>
public sealed class GamePicture
{
    /// <summary>The address of the picture of an item of the game, or null for none: the menu then shows the name alone.</summary>
    public string? Picture { get; set; }

    /// <summary>True when the pictures of the game have a background of their own, such as a card or a square icon: the picture then fills its tile.</summary>
    public bool FillsTile { get; set; }

    /// <summary>What players call the game, for the closed menu on a phone, such as <c>OSRS</c>.</summary>
    [Required]
    public string ShortName { get; set; } = string.Empty;

    /// <summary>The hue step of the design system.</summary>
    [Range(0, ItemTintColour.HueCount - 1)]
    public int Tint { get; set; }

    /// <summary>The hue, in steps of ten degrees, of the light behind the items of the game: chosen so that its best known item stands out.</summary>
    [Range(0, 350)]
    [RegularExpression("^[0-9]*0$")]
    public int? LightHue { get; set; }
}
