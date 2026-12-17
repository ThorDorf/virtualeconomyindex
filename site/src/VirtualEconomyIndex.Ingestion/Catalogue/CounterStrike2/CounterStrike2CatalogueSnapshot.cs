namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

/// <summary>The whole Counter-Strike 2 catalogue at one moment.</summary>
/// <param name="Skins">One record per skin.</param>
/// <param name="Variants">One record per wear of a skin.</param>
/// <param name="Containers">Cases, capsules, packages and terminals with their contents.</param>
/// <param name="Collections">Skin collections.</param>
/// <param name="SimpleItems">Stickers, agents, charms, keys, patches, music kits and graffiti.</param>
/// <param name="ContentHash">Lower-case hexadecimal SHA-256 over the bytes of all files in file-name order.</param>
/// <param name="RetrievedAtUtc">When the files were downloaded (for a last good copy: when that copy was downloaded).</param>
/// <param name="IsLastGoodCopy">True when the snapshot was read from disk instead of from a download.</param>
public sealed record CounterStrike2CatalogueSnapshot(
    IReadOnlyList<CatalogueSkin> Skins,
    IReadOnlyList<CatalogueVariant> Variants,
    IReadOnlyList<CatalogueContainer> Containers,
    IReadOnlyList<CatalogueCollection> Collections,
    IReadOnlyList<CatalogueSimpleItem> SimpleItems,
    string ContentHash,
    DateTime RetrievedAtUtc,
    bool IsLastGoodCopy);
