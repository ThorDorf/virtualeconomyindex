namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The numbers of the selection rule of EXP-043; they come from configuration, never from code.</summary>
/// <param name="MinimumPriceUnitedStatesDollars">The smallest <c>prices.usd</c> of a candidate printing.</param>
/// <param name="MaximumCards">The number of cards taken, most played first.</param>
/// <param name="MinimumCards">Fewer cards than this is an error.</param>
public sealed record PilotCardSelectionOptions(decimal MinimumPriceUnitedStatesDollars, int MaximumCards, int MinimumCards);
