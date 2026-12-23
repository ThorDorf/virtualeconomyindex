using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.ItemTint;

namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>The drawing and the colour that stand for a game. The drawings are our own: no artwork of a publisher.</summary>
public sealed class GamePicture
{
    /// <summary>The file name of the drawing in <c>wwwroot/images/objects</c>, without its width, such as <c>coins-orange</c>.</summary>
    [Required]
    public string Drawing { get; set; } = string.Empty;

    /// <summary>The drawing as the picture of an item, for parts that show items.</summary>
    public string ImageKey => ItemDrawing.Prefix + Drawing;

    /// <summary>What players call the game, for the closed menu on a phone, such as <c>OSRS</c>.</summary>
    [Required]
    public string ShortName { get; set; } = string.Empty;

    /// <summary>The hue step of the design system.</summary>
    [Range(0, ItemTintColour.HueCount - 1)]
    public int Tint { get; set; }

    /// <summary>The address of the drawing in the smaller of its two stored widths.</summary>
    public string Url => $"/images/objects/{Drawing}-256.webp";
}
