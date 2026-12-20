namespace VirtualEconomyIndex.Ingestion.Connectors.Scryfall;

/// <summary>One line of the compact staged file: one usable printing and its dollar price as written in the bulk file.</summary>
public sealed record ScryfallStagedLine(string ExternalItemIdentifier, string MarketHashName, string LowestPrice);
