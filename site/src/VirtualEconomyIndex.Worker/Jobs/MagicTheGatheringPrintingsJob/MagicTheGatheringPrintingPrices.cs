namespace VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringPrintingsJob;

/// <summary>The printings of the followed cards with their prices, read from one Scryfall file.</summary>
/// <param name="Source">The bulk file, the cards and the settings they come from; the file is read again only when one of these changed.</param>
/// <param name="Cards">The printings by the oracle identifier of the card.</param>
public sealed record MagicTheGatheringPrintingPrices(string Source, IReadOnlyDictionary<string, MagicTheGatheringCardPrintings> Cards);

/// <summary>The printings of one card.</summary>
/// <param name="TotalCount">All printings with a price.</param>
/// <param name="Shown">The kept ones, the cheapest first.</param>
public sealed record MagicTheGatheringCardPrintings(int TotalCount, IReadOnlyList<MagicTheGatheringPricedPrinting> Shown);

/// <summary>One printing with its price.</summary>
public sealed record MagicTheGatheringPricedPrinting(string ScryfallIdentifier, string SetName, int? ReleaseYear, decimal PriceUnitedStatesDollars, string PictureAddress);
