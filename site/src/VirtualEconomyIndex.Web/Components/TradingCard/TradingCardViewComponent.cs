using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Web.Components.ItemTint;

namespace VirtualEconomyIndex.Web.Components.TradingCard;

/// <summary>
/// A trading card drawn by us: a metal frame, a face in the colour of the card with its own price line as the landscape, and a foil that
/// follows the pointer (script <c>trading-card</c>). Every size follows the width it is given, so one part serves a stage, a fan
/// (<c>trading-card-fan</c>) and the pocket of a binder (<c>trading-card-binder</c>). Without the script it is a still card.
/// </summary>
public sealed class TradingCardViewComponent : ViewComponent
{
    private const int Width = 300;
    private const int Height = 420;

    /// <summary>The highest and the lowest point of the price line.</summary>
    private const int LineTop = 140;
    private const int LineBottom = 268;

    /// <summary>The echoes below the line: each lies lower and is flatter than the one before.</summary>
    private const int RidgeCount = 5;
    private const int RidgeStep = 33;
    private const decimal RidgeFlattening = 0.17m;

    /// <summary>With fewer changes the line of a card is as soft as its echoes.</summary>
    private const int MinimumChangeCount = 3;

    /// <summary>A longer name is set smaller, so that it ends above the price line.</summary>
    private const int LongNameLength = 30;

    /// <summary>How far the closing lines lie outside the drawing, so that their stroke is not seen.</summary>
    private const int Outside = 10;

    public IViewComponentResult Invoke(TradingCardContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var look = content.Look;
        var cssClass = $"trading-card trading-card--{Lower(look.Tone)} trading-card--frame-{Lower(look.Frame)} trading-card--foil-{Lower(look.Foil)}{(IsQuiet(content.DailyCloses) ? " trading-card--quiet" : null)}{(IsLong(content.Name) ? " trading-card--long-name" : null)}";
        var model = new TradingCardViewModel(
            content,
            ItemTintColour.AttributeValue(look.Hue),
            cssClass,
            BuildRidges(content.DailyCloses),
            string.Create(CultureInfo.InvariantCulture, $"0 0 {Width} {Height}"));

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/TradingCard/Default.cshtml", model);
    }

    internal static bool IsLong(string name) => name.Length > LongNameLength;

    /// <summary>Whether the price changed on fewer days than make a line worth looking at.</summary>
    internal static bool IsQuiet(IReadOnlyList<decimal> closes) =>
        closes.Zip(closes.Skip(1)).Count(pair => pair.First != pair.Second) < MinimumChangeCount;

    /// <summary>The price line and its echoes. A line without two different days is level.</summary>
    internal static IReadOnlyList<string> BuildRidges(IReadOnlyList<decimal> closes)
    {
        if (closes.Count < 2)
        {
            return [];
        }

        var lowest = closes.Min();
        var range = closes.Max() - lowest;
        var ridges = new List<string>(RidgeCount);
        for (var ridge = 0; ridge < RidgeCount; ridge++)
        {
            var foot = LineBottom + (ridge * RidgeStep);
            var height = (LineBottom - LineTop) * (1 - (ridge * RidgeFlattening));
            var points = new StringBuilder();
            points.Append(CultureInfo.InvariantCulture, $"{-Outside},{Height + Outside} {-Outside},{Top(closes[0]):0.#}");
            for (var index = 0; index < closes.Count; index++)
            {
                points.Append(CultureInfo.InvariantCulture, $" {(decimal)index * Width / (closes.Count - 1):0.#},{Top(closes[index]):0.#}");
            }

            points.Append(CultureInfo.InvariantCulture, $" {Width + Outside},{Top(closes[^1]):0.#} {Width + Outside},{Height + Outside}");
            ridges.Add(points.ToString());

            decimal Top(decimal close) => foot - (range == 0m ? height / 2 : (close - lowest) / range * height);
        }

        return ridges;
    }

    private static string Lower<T>(T value)
        where T : struct, Enum => value.ToString().ToLowerInvariant();
}
