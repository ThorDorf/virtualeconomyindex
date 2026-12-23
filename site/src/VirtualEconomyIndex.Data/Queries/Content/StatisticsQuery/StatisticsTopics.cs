#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>The topics of the statistics pages, and the game, indexes and item classes they are about.</summary>
public static class StatisticsTopics
{
    public const string CasePrices = "cs2-case-prices";
    public const string MostExpensiveSkins = "most-expensive-cs2-skins";
    public const string MarketplaceFees = "cs2-marketplace-fees";
    public const string SkinPriceTrends = "cs2-skin-price-trends";

    internal const string GameSlug = "cs2";
    internal const string SkinIndexSlug = "cs2-100";
    internal const string CaseIndexSlug = "cs2-case-index";

    internal static readonly string[] SkinClassKeys = ["WeaponSkin", "Knife", "Gloves"];

    /// <summary>Whether the statistics count items of this class as skins.</summary>
    public static bool IsSkin(string? itemClassKey) => SkinClassKeys.Contains(itemClassKey);
}
