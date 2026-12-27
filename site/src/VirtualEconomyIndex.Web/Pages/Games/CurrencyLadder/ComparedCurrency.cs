using System.Globalization;

namespace VirtualEconomyIndex.Web.Pages.Games.CurrencyLadder;

/// <summary>The second currency of a game with its price in the first one.</summary>
public sealed record ComparedCurrency(string Name, string Plural, decimal Price)
{
    /// <summary>
    /// An amount below one says little to a player, so a cheap item is told the other way round: how many of it one piece of
    /// the currency buys. Null for the currency itself and for an item without a price.
    /// </summary>
    public (string Amount, bool IsPiecesForOne, string Currency)? WorthOf(string itemName, decimal? price)
    {
        if (price is not > 0m || itemName == Name)
        {
            return null;
        }

        var worth = price.Value / Price;
        var amount = CurrencyLadderSection.FormatAmount(worth >= 1m ? worth : 1m / worth);
        return worth >= 1m
            ? (amount, false, amount == 1m.ToString(CultureInfo.InvariantCulture) ? Name : Plural)
            : (amount, true, Name);
    }
}
