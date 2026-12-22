using System.Globalization;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;

namespace VirtualEconomyIndex.Worker.Jobs.PokemonCardsCatalogueImportJob;

/// <summary>Chooses which cards the site follows and how each is named: the most valuable cards of every set.</summary>
internal static class PokemonCardSelector
{
    /// <summary>
    /// The cards already followed and the new ones, set by set with the newest set first and the most valuable card of a set first.
    /// </summary>
    public static IReadOnlyList<ExchangeCatalogueItem> Select(
        IReadOnlyCollection<TcgCsvCard> cards,
        IReadOnlySet<string> followedSourceKeys,
        DateOnly today,
        PokemonCardsCatalogueImportJobOptions options)
    {
        var lastReleaseDay = today.AddDays(-options.DaysAfterRelease);
        var items = new List<ExchangeCatalogueItem>();

        // Grouped by name, because a set with a second print run can be listed twice under one name.
        foreach (var set in cards.GroupBy(card => card.SetName, StringComparer.Ordinal).OrderByDescending(set => set.Max(card => card.SetReleasedOn)).ThenBy(set => set.Key, StringComparer.Ordinal))
        {
            var ranked = set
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
                : candidates.Except(followed).Take(Math.Max(0, options.MaximumCardsPerSet - followed.Count));
            items.AddRange(followed.Concat(added).OrderByDescending(entry => entry.Prices[0].MarketPrice).Select(entry => CreateItem(entry.Card, entry.Prices)));
        }

        return items;
    }

    /// <summary>Players name a card by its name, its number and its set: "Umbreon VMAX 215/203 Evolving Skies".</summary>
    internal static string CreateName(TcgCsvCard card) => string.Create(CultureInfo.InvariantCulture, $"{card.Name} {card.Number} {card.SetName}");

    private static string GetSourceKey(TcgCsvCard card) => card.ProductIdentifier.ToString(CultureInfo.InvariantCulture);

    private static List<TcgCsvPrice> OrderFinishes(IReadOnlyList<TcgCsvPrice> prices, IReadOnlyList<string> finishOrder)
    {
        var order = finishOrder.ToList();
        return [.. prices.OrderBy(price => order.IndexOf(price.Finish) is var position && position >= 0 ? position : order.Count).ThenBy(price => price.Finish, StringComparer.Ordinal)];
    }

    private static ExchangeCatalogueItem CreateItem(TcgCsvCard card, List<TcgCsvPrice> prices) => new(
        GetSourceKey(card),
        CreateName(card),
        card.SetName,
        GameAttributeSerializer.Serialize(new PokemonCard(card.Name, card.ProductIdentifier, card.SetIdentifier, card.SetName, card.Number, card.Rarity, card.CardType)),
        [.. prices.Select(price => new ExchangeCatalogueVariant(price.Finish, price.ExternalItemIdentifier))]);
}
