namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

/// <summary>Equal skins of a contract: one of them, and how many of the ten there are.</summary>
/// <param name="Row">The first of them; its number is that of the group, from 1.</param>
/// <param name="Count">How many there are.</param>
public sealed record TradeUpGroup(TradeUpRow Row, int Count)
{
    /// <summary>The group as it stands in a link: item, float, price and count.</summary>
    public string Compact => FormattableString.Invariant(
        $"{Row.Item!.ItemSlug}.{Row.Item.VariantSlug}:{Row.FloatText.Replace(',', '.')}:{Row.Price.TrimStart('$').Replace(',', '.')}:{Count}");

    public bool IsSameSkin(string itemSlug) => string.Equals(Row.Item!.ItemSlug, itemSlug, StringComparison.Ordinal);
}
