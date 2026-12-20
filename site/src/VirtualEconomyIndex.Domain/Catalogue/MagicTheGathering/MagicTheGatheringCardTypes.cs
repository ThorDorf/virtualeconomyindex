namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>Maps the type line of a card to one of the top-level categories of the pilot (EXP-043 step 4).</summary>
public static class MagicTheGatheringCardTypes
{
    /// <summary>The card types that have a category, as the first word of the type line meets them, with the category name.</summary>
    private static readonly IReadOnlyDictionary<string, string> CategoryNameByCardType = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Creature"] = "Creatures",
        ["Instant"] = "Instants",
        ["Sorcery"] = "Sorceries",
        ["Artifact"] = "Artifacts",
        ["Enchantment"] = "Enchantments",
        ["Planeswalker"] = "Planeswalkers",
        ["Land"] = "Lands",
    };

    /// <summary>Words before the card type that are not card types.</summary>
    private static readonly HashSet<string> IgnoredWords = new(StringComparer.Ordinal)
    {
        "Legendary", "Basic", "Snow", "World", "Ongoing", "Tribal", "Kindred", "Elite", "Host",
    };

    /// <summary>The category names in a fixed order; the import creates exactly these.</summary>
    public static IReadOnlyList<string> CategoryNames { get; } = CategoryNameByCardType.Values.ToList();

    /// <summary>
    /// The category name of the first card type of the type line (the part before <c>—</c>, and of a card with two faces
    /// the front face), or null when that type has no category (for example <c>Battle</c>).
    /// </summary>
    public static string? GetCategoryName(string typeLine)
    {
        ArgumentNullException.ThrowIfNull(typeLine);

        var frontFace = typeLine.Split("//", 2, StringSplitOptions.TrimEntries)[0];
        var types = frontFace.Split('—', 2, StringSplitOptions.TrimEntries)[0];
        foreach (var word in types.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (IgnoredWords.Contains(word))
            {
                continue;
            }

            return CategoryNameByCardType.GetValueOrDefault(word);
        }

        return null;
    }
}
