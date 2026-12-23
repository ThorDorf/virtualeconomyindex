using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.ItemTint;

namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>The picture and the colour that stand for a game: one of our own drawings, or a picture of a famous item.</summary>
public sealed class GamePicture
{
    /// <summary>The file name of the drawing in <c>wwwroot/images/objects</c>, without its width, such as <c>coins-orange</c>, or the address of the picture of an item.</summary>
    [Required]
    public string Drawing { get; set; } = string.Empty;

    /// <summary>The drawing as the picture of an item, for parts that show items.</summary>
    public string ImageKey => ItemDrawing.FromSetting(Drawing);

    /// <summary>What players call the game, for the closed menu on a phone, such as <c>OSRS</c>.</summary>
    [Required]
    public string ShortName { get; set; } = string.Empty;

    /// <summary>The hue step of the design system.</summary>
    [Range(0, ItemTintColour.HueCount - 1)]
    public int Tint { get; set; }
}
