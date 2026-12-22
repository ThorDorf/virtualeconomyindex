namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The numbers of the selection rule of EXP-043; they come from configuration, never from code.</summary>
/// <param name="MinimumPriceUnitedStatesDollars">The smallest <c>prices.usd</c> of a chosen printing.</param>
/// <param name="MaximumCards">The number of cards taken, most played first.</param>
/// <param name="MinimumCards">Fewer cards than this is an error.</param>
/// <param name="ExcludedSetTypes">The kinds of set (<c>set_type</c>) whose printings are never chosen: collector versions cost far more than the ordinary card, and some may not be played.</param>
public sealed record PilotCardSelectionOptions(decimal MinimumPriceUnitedStatesDollars, int MaximumCards, int MinimumCards, IReadOnlyCollection<string> ExcludedSetTypes);
