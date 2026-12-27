using VirtualEconomyIndex.Web.Components.TradingCard;

namespace VirtualEconomyIndex.Web.Pages.PokemonYear;

/// <summary>One Pokémon in a row of the ranking.</summary>
public sealed record PokemonYearTile(string Name, string Url, string Rank, string Times, TradingCardPicture? Picture);

/// <summary>A row of the ranking with its heading.</summary>
public sealed record PokemonYearRow(string Identifier, string Heading, IReadOnlyList<PokemonYearTile> Tiles);
