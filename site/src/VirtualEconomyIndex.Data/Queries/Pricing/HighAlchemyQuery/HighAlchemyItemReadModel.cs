#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="Name">The item.</param>
/// <param name="ItemPagePath">The item page, or null while that page is hidden.</param>
/// <param name="Price">What the item costs, in coins.</param>
/// <param name="AlchemyValue">The coins the spell gives for it.</param>
/// <param name="ProfitPerCast">What is left of those coins after the item and the rune.</param>
/// <param name="BuyLimit">How many a player can buy in four hours, or null when unknown.</param>
/// <param name="DailyVolume">The units traded on a day, on average over the window, or null when none are known.</param>
public sealed record HighAlchemyItemReadModel(
    string Name,
    string? ItemPagePath,
    decimal Price,
    decimal AlchemyValue,
    decimal ProfitPerCast,
    int? BuyLimit,
    decimal? DailyVolume)
{
    /// <summary>The picture of the item as the catalogue stores it, or null.</summary>
    public string? ImageSourceUrl { get; init; }

    /// <summary>True when only members can use the item.</summary>
    public bool IsMembersOnly { get; init; }
}
