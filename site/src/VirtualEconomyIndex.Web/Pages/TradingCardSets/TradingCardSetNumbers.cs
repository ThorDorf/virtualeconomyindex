using System.Globalization;
using System.Text.RegularExpressions;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.TradingCardSets;

/// <summary>Tells from the printed numbers whether a list holds a whole set, so that no page promises all cards when some are missing.</summary>
internal static partial class TradingCardSetNumbers
{
    /// <summary>
    /// True when the numbers run from 1 without a gap and reach the size printed on the cards, also inside a part with letters of
    /// its own, such as TG01 to TG30, and no number stands for two cards.
    /// </summary>
    public static bool AreComplete(IReadOnlyCollection<TradingCardSetCard> cards)
    {
        ArgumentNullException.ThrowIfNull(cards);

        if (cards.Select(card => card.Number).Distinct(StringComparer.Ordinal).Count() != cards.Count)
        {
            return false;
        }

        return cards
            .Select(card => Number().Match(card.Number))
            .Where(match => match.Success)
            .GroupBy(match => match.Groups["letters"].Value, match => (Position: Read(match.Groups["position"]), Size: Read(match.Groups["size"])))
            .All(part => part.Select(number => number.Position).Distinct().Count() == part.Max(number => number.Position)
                && part.Min(number => number.Position) == 1
                && part.Max(number => number.Size) <= part.Max(number => number.Position));
    }

    private static int Read(Group digits) => digits.Success ? int.Parse(digits.Value, NumberStyles.None, CultureInfo.InvariantCulture) : 0;

    /// <summary>"050a/147", "TG01/TG30" and "SL11"; "R/RGB" is no number.</summary>
    [GeneratedRegex(@"^(?<letters>[A-Za-z]*) ?(?<position>[0-9]{1,6})[a-z]?(?:/[A-Za-z]*(?<size>[0-9]{1,6}))?", RegexOptions.CultureInvariant)]
    private static partial Regex Number();
}
