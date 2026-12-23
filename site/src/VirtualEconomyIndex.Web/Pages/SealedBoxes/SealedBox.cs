namespace VirtualEconomyIndex.Web.Pages.SealedBoxes;

/// <summary>How a sealed product stands in a list by set.</summary>
/// <param name="SetName">The set, such as <c>Delta Reign</c>.</param>
/// <param name="VersionName">What distinguishes it from the usual box of the set, such as <c>Pokémon Center, Walking Wake</c>; empty for the usual box.</param>
/// <param name="IsOther">Whether it stands below the list: two boxes sold together, or a product of no set.</param>
/// <param name="ShopPrice">What it cost in shops when it came out, in United States dollars, or null when no source tells.</param>
/// <param name="ShopPriceSource">The name of the source of <paramref name="ShopPrice"/>.</param>
public sealed record SealedBox(string SetName, string VersionName, bool IsOther, decimal? ShopPrice, string? ShopPriceSource);
