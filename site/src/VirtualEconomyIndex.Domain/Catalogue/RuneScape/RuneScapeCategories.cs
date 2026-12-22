#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The top-level categories of the RuneScape games: the one division of all items that the price source publishes.</summary>
public static class RuneScapeCategories
{
    public const string FreeToPlay = "Free-to-play items";

    public const string Members = "Members items";

    /// <summary>In the order of the lists.</summary>
    public static IReadOnlyList<string> Names { get; } = [FreeToPlay, Members];

    public static string GetCategoryName(RuneScapeItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.IsMembersOnly ? Members : FreeToPlay;
    }
}
