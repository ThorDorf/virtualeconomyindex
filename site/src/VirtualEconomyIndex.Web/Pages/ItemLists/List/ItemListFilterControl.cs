namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>What the choices of a filter are shown as.</summary>
public enum ItemListFilterControl
{
    /// <summary>A row of words, with a dot in the colour of the choice where it has one.</summary>
    Chips,

    /// <summary>A row of pictures, each the dearest item of its choice.</summary>
    Pictures,

    /// <summary>One end of the price slider.</summary>
    PriceRange,
}
