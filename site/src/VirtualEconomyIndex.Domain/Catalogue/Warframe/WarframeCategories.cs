#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The top-level categories of Warframe, from the tags of warframe.market.</summary>
public static class WarframeCategories
{
    private const string PrimeSets = "Prime sets";
    private const string PrimeParts = "Prime parts";
    private const string Arcanes = "Arcanes";
    private const string Mods = "Mods";
    private const string OtherSets = "Other sets";
    private const string Other = "Weapons and other items";

    /// <summary>In the order of the lists.</summary>
    public static IReadOnlyList<string> Names { get; } = [PrimeSets, PrimeParts, Arcanes, Mods, OtherSets, Other];

    /// <summary>A primed mod also has the tag of its kind, so the kind is looked at before "prime".</summary>
    public static string GetCategoryName(IReadOnlyCollection<string> tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        return tags.Contains("mod") ? Mods
            : tags.Contains("arcane_enhancement") ? Arcanes
            : tags.Contains("set") ? (tags.Contains("prime") ? PrimeSets : OtherSets)
            : tags.Contains("prime") ? PrimeParts
            : Other;
    }
}
