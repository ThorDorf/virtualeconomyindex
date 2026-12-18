namespace VirtualEconomyIndex.Data.Queries;

/// <summary>The game and the displayed marketplaces, loaded by one statement and cached on its own.</summary>
internal sealed record CalculatorPricesGameContext(
    short GameIdentifier,
    IReadOnlyList<CalculatorPricesDisplayedMarketplace> Marketplaces);
