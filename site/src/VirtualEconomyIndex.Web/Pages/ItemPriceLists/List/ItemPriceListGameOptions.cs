namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>The price lists of one game.</summary>
public sealed class ItemPriceListGameOptions
{
    /// <summary>The page about the source of the prices, which every list links to.</summary>
    public string SourceUrl { get; set; } = string.Empty;

    /// <summary>The sources in <c>source_price_daily</c> whose volumes count.</summary>
    public IList<string> VolumeSourceNames { get; } = [];

    /// <summary>The experience a skill needs for its highest level.</summary>
    public int ExperienceForHighestLevel { get; set; }

    /// <summary>The lists by slug. The slug is the last part of the address and the prefix of the texts of the list.</summary>
    public Dictionary<string, ItemPriceListDefinition> Lists { get; } = new(StringComparer.Ordinal);
}
