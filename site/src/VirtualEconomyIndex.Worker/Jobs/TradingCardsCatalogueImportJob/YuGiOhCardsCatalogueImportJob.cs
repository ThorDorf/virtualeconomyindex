using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;

namespace VirtualEconomyIndex.Worker.Jobs.TradingCardsCatalogueImportJob;

/// <summary>The Yu-Gi-Oh! cards (EXP-052). Everything but their names and facts is in <see cref="TradingCardsCatalogueImportJobBase"/>.</summary>
public sealed class YuGiOhCardsCatalogueImportJob(
    VirtualEconomyIndexDbContext database,
    [FromKeyedServices("TcgCsvYuGiOh")] TcgCsvSnapshot snapshot,
    ExchangeCatalogueWriter writer,
    ITradingCardSetStore setStore,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<TradingCardsCatalogueImportJobOptions> options,
    TimeProvider timeProvider)
    : TradingCardsCatalogueImportJobBase(TcgCsvYuGiOhConnector.StaticConnectorName, database, snapshot, writer, setStore, connectorOptions, options, timeProvider)
{
    public override string Name => nameof(YuGiOhCardsCatalogueImportJob);

    protected override IReadOnlyDictionary<int, string> CreateNames(IReadOnlyCollection<TcgCsvCard> cards) => CreateCardNames(cards);

    protected override IItemAttributes CreateAttributes(TcgCsvCard card) => CreateCardAttributes(card);

    /// <summary>
    /// Players name a card by its name and its set code: "Dark Magician Girl MFC-000". The code holds the set. The rarity is added
    /// where one code comes in several, and the set where a later print carries the same code.
    /// </summary>
    internal static IReadOnlyDictionary<int, string> CreateCardNames(IReadOnlyCollection<TcgCsvCard> cards)
    {
        var distinct = cards.DistinctBy(card => card.ProductIdentifier).ToList();
        var rarities = distinct
            .GroupBy(card => (card.SetIdentifier, card.Name, card.Number))
            .Where(group => group.Select(card => card.Rarity).Distinct(StringComparer.Ordinal).Skip(1).Any())
            .Select(group => group.Key)
            .ToHashSet();
        var names = distinct
            .Select(card => (Card: card, Name: string.Create(
                CultureInfo.InvariantCulture,
                $"{card.Name}{(card.Rarity is not null && rarities.Contains((card.SetIdentifier, card.Name, card.Number)) ? $" ({card.Rarity})" : string.Empty)} {card.Number}")))
            .ToList();
        var repeated = names
            .GroupBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Select(entry => entry.Card.SetName).Distinct(StringComparer.Ordinal).Skip(1).Any())
            .Select(group => group.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return names.ToDictionary(entry => entry.Card.ProductIdentifier, entry => repeated.Contains(entry.Name) ? $"{entry.Name} {entry.Card.SetName}" : entry.Name);
    }

    internal static IItemAttributes CreateCardAttributes(TcgCsvCard card) =>
        new YuGiOhCard(card.Name, card.ProductIdentifier, card.SetIdentifier, card.SetName, card.Number, card.Rarity, card.CardType);
}
