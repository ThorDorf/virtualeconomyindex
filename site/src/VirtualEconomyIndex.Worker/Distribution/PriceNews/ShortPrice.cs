using System.Globalization;
using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>Shortens a written price as players say it: 81.8b gp, 13.8k gp, $187.</summary>
public static partial class ShortPrice
{
    private const int CentsUntil = 10;

    public static string Of(string price) => Number().Replace(price, match =>
    {
        var number = decimal.Parse(match.Value, NumberStyles.Number, CultureInfo.InvariantCulture);
        return number switch
        {
            >= 1_000_000_000 => Three(number / 1_000_000_000) + "b",
            >= 1_000_000 => Three(number / 1_000_000) + "m",
            >= 10_000 => Three(number / 1000) + "k",
            >= CentsUntil => number.ToString("#,0", CultureInfo.InvariantCulture),
            _ => match.Value,
        };
    });

    /// <summary>Three figures: 187, 13.8, 1.39.</summary>
    private static string Three(decimal number) =>
        number.ToString(number >= 100 ? "0" : number >= 10 ? "0.#" : "0.##", CultureInfo.InvariantCulture);

    [GeneratedRegex(@"\d[\d,]*(\.\d+)?", RegexOptions.CultureInvariant)]
    private static partial Regex Number();
}
