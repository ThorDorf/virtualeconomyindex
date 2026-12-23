using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Web.Components.TradingCardSetWorth;

/// <summary>What some cards cost together, today and on each of the last days.</summary>
/// <param name="Price">The sum of their prices today.</param>
/// <param name="ChangePercent">The change of the sum in 30 days, from the change of every card; null without a line or when one odd sale moved a card.</param>
/// <param name="DailyTotals">The sum of the same cards on every day, oldest first; empty when a card has no line.</param>
public sealed record TradingCardSetTotal(decimal Price, decimal? ChangePercent, IReadOnlyList<decimal> DailyTotals)
{
    /// <param name="cards">Cards with a price. A day without a close keeps the close before it, and a card that is newer than the line its first one.</param>
    /// <param name="confirmationRule">With a card whose move it does not confirm the sum gets no change.</param>
    public static TradingCardSetTotal Of(IReadOnlyList<ItemListItemReadModel> cards, PriceConfirmationRule confirmationRule)
    {
        ArgumentNullException.ThrowIfNull(cards);

        var price = cards.Sum(card => card.ReferencePrice!.Amount);
        if (cards.Any(card => card.Sparkline.Count == 0))
        {
            return new TradingCardSetTotal(price, null, []);
        }

        var days = cards.SelectMany(card => card.Sparkline.Select(point => point.Date)).Distinct().Order().ToList();
        var totals = days
            .Select(day => cards.Sum(card => (card.Sparkline.LastOrDefault(point => point.Date <= day) ?? card.Sparkline[0]).Value))
            .ToList();
        var before = cards.Sum(card => card.ChangePercent30Days is > -100m and { } percent
            ? card.ReferencePrice!.Amount / (1m + percent / 100m)
            : card.Sparkline[0].Value);
        var change = totals.Count > 1 && before > 0m && cards.All(IsConfirmed)
            ? (price / before - 1m) * 100m
            : (decimal?)null;
        return new TradingCardSetTotal(price, change, totals);

        // The stored change of a card is empty both for an odd sale and for a card without a price 30 days ago.
        bool IsConfirmed(ItemListItemReadModel card)
        {
            decimal[] closes = [.. card.Sparkline.Select(point => point.Value), card.ReferencePrice!.Amount];
            return card.ChangePercent30Days is not null || closes[0] <= 0m || confirmationRule.IsConfirmed((closes[^1] / closes[0] - 1m) * 100m, closes);
        }
    }
}
