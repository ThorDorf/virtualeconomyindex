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

/// <summary>The Pokémon cards. Everything but their names and facts is in <see cref="TradingCardsCatalogueImportJobBase"/>.</summary>
public sealed class PokemonCardsCatalogueImportJob(
    VirtualEconomyIndexDbContext database,
    [FromKeyedServices("TcgCsv")] TcgCsvSnapshot snapshot,
    ExchangeCatalogueWriter writer,
    ITradingCardSetStore setStore,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<TradingCardsCatalogueImportJobOptions> options,
    TimeProvider timeProvider)
    : TradingCardsCatalogueImportJobBase(TcgCsvConnector.StaticConnectorName, database, snapshot, writer, setStore, connectorOptions, options, timeProvider)
{
    public override string Name => nameof(PokemonCardsCatalogueImportJob);

    protected override IReadOnlyDictionary<int, string> CreateNames(IReadOnlyCollection<TcgCsvCard> cards) => CreateCardNames(cards);

    protected override IItemAttributes CreateAttributes(TcgCsvCard card) => CreateCardAttributes(card);

    /// <summary>Players name a card by its name, its number and its set: "Umbreon VMAX 215/203 Evolving Skies".</summary>
    internal static IReadOnlyDictionary<int, string> CreateCardNames(IReadOnlyCollection<TcgCsvCard> cards) => cards
        .DistinctBy(card => card.ProductIdentifier)
        .ToDictionary(card => card.ProductIdentifier, card => string.Create(CultureInfo.InvariantCulture, $"{card.Name} {card.Number} {card.SetName}"));

    internal static IItemAttributes CreateCardAttributes(TcgCsvCard card) =>
        new PokemonCard(card.Name, card.ProductIdentifier, card.SetIdentifier, card.SetName, card.Number, card.Rarity, card.CardType);
}
