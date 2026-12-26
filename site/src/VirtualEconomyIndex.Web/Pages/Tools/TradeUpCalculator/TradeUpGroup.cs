using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

/// <summary>Equal skins of a contract: one of them, and how many there are.</summary>
/// <param name="Row">The first of them; its number is that of the group, from 1.</param>
/// <param name="Count">How many there are.</param>
public sealed record TradeUpGroup(TradeUpRow Row, int Count)
{
    /// <summary>The group as it stands in a link: item, float, own price and count.</summary>
    public string Compact => FormattableString.Invariant(
        $"{Row.Item!.ItemSlug}.{Row.Item.VariantSlug}:{Row.FloatText.Replace(',', '.')}:{Row.OwnPriceCents / 100m:0.00}:{Count}");

    /// <summary>The highest float of these skins at which every result keeps its exterior; null when it is not known.</summary>
    public decimal? HighestFloat { get; init; }

    /// <summary>Whether it is the same skin of the same kind; its exterior may differ.</summary>
    public bool IsSameSkin(TradeUpContractInputReadModel skin) =>
        string.Equals(Row.Item!.ItemSlug, skin.ItemSlug, StringComparison.Ordinal) && Row.Item.IsStatTrak == skin.IsStatTrak && Row.Item.IsSouvenir == skin.IsSouvenir;
}
