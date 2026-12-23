namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Why an item is related to the item of the page. An item that fits several groups is listed in the first one only.</summary>
public enum ItemPageRelatedItemGroup
{
    /// <summary>Another item of the same collection.</summary>
    SameCollection = 1,

    /// <summary>Another item of the same deepest category: the weapon of a skin.</summary>
    SameCategory = 2,

    /// <summary>One of the items of the same class nearest in reference price.</summary>
    NearestPrice = 3,

    /// <summary>Another item whose name shares a word that few items of the game have; listed right after the collection.</summary>
    SimilarName = 4,
}
