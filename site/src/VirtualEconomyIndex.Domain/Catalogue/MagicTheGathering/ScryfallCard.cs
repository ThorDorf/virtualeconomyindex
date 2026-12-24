namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>
/// The fields of one card object of the Scryfall <c>default_cards</c> bulk file that <see cref="PilotCardSelector"/> and the
/// catalogue import read. One printing of one card.
/// </summary>
/// <param name="ScryfallIdentifier">The Scryfall card identifier (<c>id</c>).</param>
/// <param name="OracleIdentifier">The identifier shared by every printing of one card (<c>oracle_id</c>); empty for a <c>reversible_card</c>, which carries it on its faces only.</param>
/// <param name="Name">The card name.</param>
/// <param name="Language">The language code (<c>lang</c>), for example <c>en</c>.</param>
/// <param name="Games">The games the printing exists in (<c>games</c>), for example <c>paper</c>.</param>
/// <param name="Finishes">The finishes the printing exists in (<c>finishes</c>), for example <c>nonfoil</c>.</param>
/// <param name="Layout">The Scryfall layout, for example <c>normal</c> or <c>token</c>.</param>
/// <param name="UnitedStatesDollarPrice">The price in United States dollars of the non-foil printing (<c>prices.usd</c>), or null.</param>
/// <param name="PopularityRank">The Commander popularity rank (<c>edhrec_rank</c>; lower is more played), or null.</param>
/// <param name="ReleasedOn">The release date of the printing (<c>released_at</c>), or null.</param>
/// <param name="SetCode">The set code (<c>set</c>).</param>
/// <param name="SetName">The set name (<c>set_name</c>).</param>
/// <param name="SetType">The kind of set (<c>set_type</c>), for example <c>expansion</c>, <c>commander</c> or <c>box</c>.</param>
/// <param name="CollectorNumber">The collector number, which is text (<c>146</c>, <c>146a</c>, <c>★12</c>).</param>
/// <param name="Rarity">The rarity key (<c>common</c>, <c>uncommon</c>, <c>rare</c>, <c>mythic</c>, ...).</param>
/// <param name="TypeLine">The type line, for example <c>Legendary Creature — Elf Druid</c>.</param>
/// <param name="ManaCost">The mana cost, for example <c>{1}{G}</c>, or null for a card without one.</param>
/// <param name="Colours">The colour letters (<c>colors</c>), empty for a colourless card.</param>
/// <param name="TcgplayerProductIdentifier">The product at TCGplayer whose market price this is (<c>tcgplayer_id</c>), or null.</param>
public sealed record ScryfallCard(
    string ScryfallIdentifier,
    string OracleIdentifier,
    string Name,
    string Language,
    IReadOnlyList<string> Games,
    IReadOnlyList<string> Finishes,
    string Layout,
    decimal? UnitedStatesDollarPrice,
    int? PopularityRank,
    DateOnly? ReleasedOn,
    string SetCode,
    string SetName,
    string SetType,
    string CollectorNumber,
    string Rarity,
    string TypeLine,
    string? ManaCost,
    IReadOnlyList<string> Colours,
    int? TcgplayerProductIdentifier);
