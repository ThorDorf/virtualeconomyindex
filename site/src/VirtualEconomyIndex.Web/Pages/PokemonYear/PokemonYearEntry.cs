namespace VirtualEconomyIndex.Web.Pages.PokemonYear;

/// <summary>What happened to the cards of one Pokémon between 24 December 2025 and 23 December 2026.</summary>
/// <param name="Slug">The name in an address, such as <c>mr-mime</c>.</param>
/// <param name="Name">The name as printed, such as "Mr. Mime".</param>
/// <param name="Times">The price of the last day divided by that of the first day, for the middle one of its cards.</param>
/// <param name="Cards">How many of its card versions cost at least a dollar on the first day and had a price on both days.</param>
/// <param name="Product">The product number of the card shown: one that changed about as much as the middle one.</param>
/// <param name="Card">The name of that card.</param>
/// <param name="Set">Its set.</param>
/// <param name="Before">Its price on the first day, in United States dollars.</param>
/// <param name="After">Its price on the last day.</param>
public sealed record PokemonYearEntry(string Slug, string Name, decimal Times, int Cards, int Product, string Card, string Set, decimal Before, decimal After);
