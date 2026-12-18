namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The sort orders of an item list. Items without a reference price come last in every order but <see cref="NameAscending"/>.</summary>
public enum ItemListSort
{
    /// <summary>Listed value of the default variant, highest first (the default).</summary>
    MarketCapitalisationDescending = 0,
    PriceAscending,
    PriceDescending,
    Change7DaysDescending,
    NameAscending,
}
