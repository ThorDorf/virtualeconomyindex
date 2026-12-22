using System.Globalization;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;

namespace VirtualEconomyIndex.Worker.Jobs.TradingCardsCatalogueImportJob;

/// <summary>Chooses which cards the site follows and how each is named: the most valuable cards of every set.</summary>
internal static class TradingCardSelector
{
    /// <summary>
    /// The cards already followed and the new ones, set by set with the newest set first and the most valuable card of a set first.
    /// </summary>
    public static IReadOnlyList<ExchangeCatalogueItem> Select(
        IReadOnlyCollection<TcgCsvCard> cards,
        IReadOnlySet<string> followedSourceKeys,
        DateOnly today,
        TradingCardsCatalogueImportJobOptions options,
        Func<IReadOnlyCollection<TcgCsvCard>, IReadOnlyDictionary<int, string>> createNames,
        Func<TcgCsvCard, IItemAttributes> createAttributes)
    {
        var names = createNames(cards);
        var lastReleaseDay = today.AddDays(-options.DaysAfterRelease);
        var items = new List<ExchangeCatalogueItem>();

        // Grouped by name, because a set with a second print run can be listed twice under one name.
        foreach (var set in cards.GroupBy(card => card.SetName, StringComparer.Ordinal).OrderByDescending(set => set.Max(card => card.SetReleasedOn)).ThenBy(set => set.Key, StringComparer.Ordinal))
        {
            var ranked = set
                .Where(card => card.Prices.Count > 0)
                .Select(card => (Card: card, Prices: OrderFinishes(card.Prices, options.FinishOrder)))
                .OrderByDescending(entry => entry.Prices[0].MarketPrice)
                .ThenBy(entry => entry.Card.ProductIdentifier)
                .ToList();
            var followed = ranked.Where(entry => followedSourceKeys.Contains(GetSourceKey(entry.Card))).ToList();
            var candidates = ranked
                .Where(entry => entry.Card.SetReleasedOn <= lastReleaseDay && entry.Prices[0].MarketPrice >= options.MinimumPriceUnitedStatesDollars)
                .ToList();
            var added = followed.Count == 0 && candidates.Count < options.MinimumCardsPerSet
                ? []
                : candidates.Take(options.MaximumCardsPerSet).Except(followed);
            items.AddRange(followed.Concat(added).OrderByDescending(entry => entry.Prices[0].MarketPrice).Select(entry => CreateItem(entry.Card, entry.Prices, names[entry.Card.ProductIdentifier], createAttributes(entry.Card))));
        }

        return items;
    }

    private static string GetSourceKey(TcgCsvCard card) => card.ProductIdentifier.ToString(CultureInfo.InvariantCulture);

    private static List<TcgCsvPrice> OrderFinishes(IReadOnlyList<TcgCsvPrice> prices, IReadOnlyList<string> finishOrder)
    {
        var order = finishOrder.ToList();
        return [.. prices.OrderBy(price => order.IndexOf(price.Finish) is var position && position >= 0 ? position : order.Count).ThenBy(price => price.Finish, StringComparer.Ordinal)];
    }

    private static ExchangeCatalogueItem CreateItem(TcgCsvCard card, List<TcgCsvPrice> prices, string name, IItemAttributes attributes) => new(
        GetSourceKey(card),
        name,
        card.SetName,
        GameAttributeSerializer.Serialize<object>(attributes),
        [.. prices.Select(price => new ExchangeCatalogueVariant(price.Finish, price.ExternalItemIdentifier))]);
}
