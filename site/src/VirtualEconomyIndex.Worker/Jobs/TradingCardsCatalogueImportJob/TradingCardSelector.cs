using System.Globalization;
using System.Text.RegularExpressions;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;

namespace VirtualEconomyIndex.Worker.Jobs.TradingCardsCatalogueImportJob;

/// <summary>Chooses which cards the site follows and how each is named: the most valuable cards of every set, and the sealed products by kind.</summary>
internal static class TradingCardSelector
{
    /// <summary>
    /// The cards already followed and the new ones, set by set with the newest set first and the most valuable card of a set first. The
    /// top <see cref="TradingCardsCatalogueImportJobOptions.MaximumCardsPerSet"/> of every set come before the further cards of any, because
    /// the first items of a game get the longest history.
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
        var items = new List<(ExchangeCatalogueItem Item, bool IsFurther)>();

        // Grouped by name, because a set with a second print run can be listed twice under one name.
        foreach (var set in cards.GroupBy(card => card.SetName, StringComparer.Ordinal).OrderByDescending(set => set.Max(card => card.SetReleasedOn)).ThenBy(set => set.Key, StringComparer.Ordinal))
        {
            var ranked = set
                .Where(card => card.Prices.Count > 0)
                .Select(card => (Card: card, Prices: OrderFinishes(card.Prices, options.FinishOrder)))
                .OrderByDescending(entry => entry.Prices[0].MarketPrice)
                .ThenBy(entry => entry.Card.ProductIdentifier)
                .ToList();
            var further = ranked.Skip(options.MaximumCardsPerSet).Select(entry => entry.Card.ProductIdentifier).ToHashSet();
            var followed = ranked.Where(entry => followedSourceKeys.Contains(GetSourceKey(entry.Card))).ToList();
            var candidates = ranked
                .Where(entry => entry.Card.SetReleasedOn <= lastReleaseDay && entry.Prices[0].MarketPrice >= options.MinimumPriceUnitedStatesDollars)
                .ToList();
            var added = followed.Count == 0 && candidates.Count < options.MinimumCardsPerSet
                ? []
                : candidates
                    .Where((entry, rank) => rank < options.MaximumCardsPerSet
                        || (rank < options.MaximumValuableCardsPerSet && entry.Prices[0].MarketPrice >= options.ValuableCardPriceUnitedStatesDollars))
                    .Except(followed);
            items.AddRange(followed.Concat(added).OrderByDescending(entry => entry.Prices[0].MarketPrice).Select(entry => (
                CreateItem(entry.Card, entry.Prices, names[entry.Card.ProductIdentifier], createAttributes(entry.Card)),
                further.Contains(entry.Card.ProductIdentifier))));
        }

        return [.. items.OrderBy(entry => entry.IsFurther).Select(entry => entry.Item)];
    }

    /// <summary>
    /// The sealed products already followed and the new ones, kind by kind in the order of the options, those shown last at the end, and the most valuable first.
    /// Its name is the one the source gives it, which says the set and the kind. A group that is no set has no release to wait for: the
    /// source gives it the day of its last change.
    /// </summary>
    public static IReadOnlyList<ExchangeCatalogueItem> SelectSealedProducts(
        IReadOnlyCollection<TcgCsvCard> products,
        IReadOnlySet<string> followedSourceKeys,
        DateOnly today,
        TradingCardsCatalogueImportJobOptions options)
    {
        var lastReleaseDay = today.AddDays(-options.DaysAfterRelease);
        return
        [
            .. products
                .Where(product => product.Prices.Count > 0)
                .Select(product => (Product: product, Prices: OrderFinishes(product.Prices, options.FinishOrder), Kind: FindKind(product.Name, options.SealedProductKinds)))
                .Where(entry => entry.Kind >= 0
                    && (followedSourceKeys.Contains(GetSourceKey(entry.Product))
                        || ((entry.Product.SetReleasedOn <= lastReleaseDay || options.GroupsThatAreNoSet.Contains(entry.Product.SetName, StringComparer.Ordinal)) && entry.Prices[0].MarketPrice >= options.SealedProductMinimumPriceUnitedStatesDollars)))
                .OrderBy(entry => options.SealedProductKinds[entry.Kind].IsShownLast)
                .ThenBy(entry => entry.Kind)
                .ThenByDescending(entry => entry.Prices[0].MarketPrice)
                .ThenBy(entry => entry.Product.ProductIdentifier)
                .Select(entry => CreateSealedProduct(entry.Product, entry.Prices, options.SealedProductKinds[entry.Kind].Name, options)),
        ];
    }

    private static ExchangeCatalogueItem CreateSealedProduct(TcgCsvCard product, List<TcgCsvPrice> prices, string kind, TradingCardsCatalogueImportJobOptions options)
    {
        var hasSet = !options.GroupsThatAreNoSet.Contains(product.SetName, StringComparer.Ordinal);
        return new ExchangeCatalogueItem(
            GetSourceKey(product),
            product.Name,
            kind,
            GameAttributeSerializer.Serialize(new SealedTradingCardProduct(
                kind,
                product.ProductIdentifier,
                product.SetIdentifier,
                hasSet ? product.SetName : null,
                hasSet ? product.SetReleasedOn : null)),
            [.. prices.Select(price => new ExchangeCatalogueVariant(price.Finish, price.ExternalItemIdentifier))])
        {
            Picture = product.ProductIdentifier.ToString(CultureInfo.InvariantCulture),
        };
    }

    private static int FindKind(string name, IReadOnlyList<SealedProductKindOptions> kinds)
    {
        for (var index = 0; index < kinds.Count; index++)
        {
            if (Regex.IsMatch(name, kinds[index].NamePattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            {
                return index;
            }
        }

        return -1;
    }

    private static string GetSourceKey(TcgCsvCard card) => card.ProductIdentifier.ToString(CultureInfo.InvariantCulture);

    /// <summary>The finishes of a card with its main one first.</summary>
    internal static List<TcgCsvPrice> OrderFinishes(IReadOnlyList<TcgCsvPrice> prices, IReadOnlyList<string> finishOrder)
    {
        var order = finishOrder.ToList();
        return [.. prices.OrderBy(price => order.IndexOf(price.Finish) is var position && position >= 0 ? position : order.Count).ThenBy(price => price.Finish, StringComparer.Ordinal)];
    }

    private static ExchangeCatalogueItem CreateItem(TcgCsvCard card, List<TcgCsvPrice> prices, string name, IItemAttributes attributes) => new(
        GetSourceKey(card),
        name,
        card.SetName,
        GameAttributeSerializer.Serialize<object>(attributes),
        [.. prices.Select(price => new ExchangeCatalogueVariant(price.Finish, price.ExternalItemIdentifier))])
    {
        Picture = card.ProductIdentifier.ToString(CultureInfo.InvariantCulture),
    };
}
