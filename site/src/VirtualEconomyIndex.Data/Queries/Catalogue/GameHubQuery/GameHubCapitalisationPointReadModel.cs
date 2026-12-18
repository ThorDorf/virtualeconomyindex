namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The listed value of the whole game at one daily close.</summary>
public sealed record GameHubCapitalisationPointReadModel(DateOnly Date, decimal ListedValue);
