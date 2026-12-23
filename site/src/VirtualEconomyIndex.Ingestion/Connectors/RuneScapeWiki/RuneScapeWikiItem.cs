namespace VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;

/// <summary>One item of the item list. The examine text and the icon are the game's and the wiki's, so they are never read.</summary>
public sealed record RuneScapeWikiItem(
    int Identifier,
    string Name,
    bool IsMembersOnly,
    int? BuyLimit,
    int? LowAlchemyValue,
    int? HighAlchemyValue,
    int? StoreValue);
