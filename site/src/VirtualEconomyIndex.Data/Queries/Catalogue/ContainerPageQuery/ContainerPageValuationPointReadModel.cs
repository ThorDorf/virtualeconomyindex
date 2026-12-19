namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One day of the valuation history; the amounts are in United States dollars.</summary>
public sealed record ContainerPageValuationPointReadModel(DateOnly Date, decimal ExpectedValue, decimal OpeningCost);
