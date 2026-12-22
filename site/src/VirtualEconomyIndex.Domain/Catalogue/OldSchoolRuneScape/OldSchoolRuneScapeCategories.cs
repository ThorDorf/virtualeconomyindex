#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The top-level categories of Old School RuneScape: the one division of all items that the price source publishes.</summary>
public static class OldSchoolRuneScapeCategories
{
    public const string FreeToPlay = "Free-to-play items";

    public const string Members = "Members items";

    /// <summary>In the order of the lists.</summary>
    public static IReadOnlyList<string> Names { get; } = [FreeToPlay, Members];

    public static string GetCategoryName(OldSchoolRuneScapeItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.IsMembersOnly ? Members : FreeToPlay;
    }
}
