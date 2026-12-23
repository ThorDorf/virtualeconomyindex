namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>
/// One entry of the frozen pilot list <c>pilot-cards.json</c>: the printing chosen for one card (URL-5: the list never
/// changes after it is written). The first eight fields are the ones the task names; set name, mana cost and colours
/// are added because the attribute records need them.
/// </summary>
/// <param name="ScryfallIdentifier">The Scryfall card identifier of the chosen printing.</param>
/// <param name="OracleIdentifier">The oracle identifier, which is <c>items.source_key</c>.</param>
/// <param name="Name">The card name.</param>
/// <param name="SetCode">The set code of the chosen printing.</param>
/// <param name="SetName">The set name of the chosen printing.</param>
/// <param name="CollectorNumber">The collector number of the chosen printing.</param>
/// <param name="Rarity">The rarity key.</param>
/// <param name="TypeLine">The type line.</param>
/// <param name="ManaCost">The mana cost, or null.</param>
/// <param name="Colours">The colour letters.</param>
/// <param name="Rank">The popularity rank (<c>edhrec_rank</c>) when the rule ran.</param>
/// <param name="TcgplayerProductIdentifier">The product at TCGplayer, by which past prices are found, or null.</param>
public sealed record PilotCard(
    string ScryfallIdentifier,
    string OracleIdentifier,
    string Name,
    string SetCode,
    string SetName,
    string CollectorNumber,
    string Rarity,
    string TypeLine,
    string? ManaCost,
    IReadOnlyList<string> Colours,
    int Rank,
    int? TcgplayerProductIdentifier);
