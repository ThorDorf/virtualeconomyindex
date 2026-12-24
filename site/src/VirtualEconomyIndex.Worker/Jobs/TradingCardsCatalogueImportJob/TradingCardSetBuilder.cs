using System.Globalization;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;

namespace VirtualEconomyIndex.Worker.Jobs.TradingCardsCatalogueImportJob;

/// <summary>Makes the complete list of a set: one card per printed number, whatever it costs.</summary>
internal static class TradingCardSetBuilder
{
    /// <summary>The sets that came out on <paramref name="releasedFrom"/> or later, by name.</summary>
    public static IReadOnlyDictionary<string, TradingCardSet> Build(
        IEnumerable<TcgCsvCard> cards,
        DateOnly releasedFrom,
        IReadOnlyList<string> finishOrder,
        DateTime pricedAtUtc) => cards
        .Where(card => !card.IsSealed && card.SetReleasedOn >= releasedFrom)
        .DistinctBy(card => card.ProductIdentifier)
        .GroupBy(card => card.SetName, StringComparer.Ordinal)
        .ToDictionary(set => set.Key, set => BuildSet([.. set], finishOrder, pricedAtUtc), StringComparer.Ordinal);

    private static TradingCardSet BuildSet(List<TcgCsvCard> cards, IReadOnlyList<string> finishOrder, DateTime pricedAtUtc)
    {
        var versions = cards.SelectMany(card => card.Prices).ToList();
        var numbers = cards
            .GroupBy(card => card.Number, StringComparer.Ordinal)

            // "Erika's Oddish (Poke Ball)" has the number of "Erika's Oddish": another version of one card, and the plain one has the shortest name.
            .Select(number => number.OrderBy(card => card.Name.Length).ThenBy(card => card.ProductIdentifier).First())
            .OrderBy(card => PositionOf(card.Number))
            .ThenBy(card => card.Number, StringComparer.Ordinal)
            .Select(card => new TradingCardSetCard(
                card.ProductIdentifier,
                card.Name,
                card.Number,
                TradingCardSelector.OrderFinishes(card.Prices, finishOrder).FirstOrDefault()?.MarketPrice))
            .ToList();
        return new TradingCardSet
        {
            Cards = GameAttributeSerializer.Serialize(numbers),
            ReleasedOn = cards.Max(card => card.SetReleasedOn),
            EveryVersionPrice = versions.Sum(version => version.MarketPrice),
            VersionCount = versions.Count,
            PricedAtUtc = pricedAtUtc,
        };
    }

    /// <summary>12 for "012/128"; a number without digits, such as "R/RGB", stands last.</summary>
    private static int PositionOf(string number) =>
        int.TryParse(number.Split('/')[0], NumberStyles.None, CultureInfo.InvariantCulture, out var position) ? position : int.MaxValue;
}
