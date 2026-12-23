using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>
/// Chooses a drawing only when the name says what the thing is. The pages may show a sword for a whip; a post that does so is
/// laughed at, so it shows no drawing instead.
/// </summary>
public sealed class DrawingChooser(IOptions<PriceNewsOptions> options)
{
    private const string UsualColour = "neutral";

    /// <summary>The name of the drawing, or null; and the colour of the picture in any case.</summary>
    public (string? DrawingName, string Colour) Choose(string itemName, string? imageSourceUrl, PriceNewsGameOptions game)
    {
        ArgumentNullException.ThrowIfNull(itemName);
        ArgumentNullException.ThrowIfNull(game);
        if (game.KnownItems.TryGetValue(itemName, out var known))
        {
            return (known, ColourOf(known) ?? UsualColour);
        }

        var colour = ColourOf(ItemDrawing.FileNameOf(imageSourceUrl)) ?? game.Colour;
        var words = itemName.Split([' ', '(', ')', '-', '|'], StringSplitOptions.RemoveEmptyEntries);
        var kind = options.Value.DrawingWords
            .FirstOrDefault(entry => words.Any(word => entry.Value.Contains(word, StringComparer.OrdinalIgnoreCase))).Key;
        return (kind is null ? null : $"{kind}-{colour}", colour);
    }

    private static string? ColourOf(string? drawingName)
    {
        var colour = drawingName?[(drawingName.LastIndexOf('-') + 1)..];
        return colour is not null && PriceCardColours.Names.Contains(colour) ? colour : null;
    }
}
