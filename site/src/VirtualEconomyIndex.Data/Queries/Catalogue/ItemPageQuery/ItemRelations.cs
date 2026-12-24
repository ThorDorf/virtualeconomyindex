using System.Collections.Frozen;
using System.Reflection;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// Which items belong together by the data of the games themselves, one embedded file per game, made by
/// <c>infrastructure/item_relations.py</c>. A line is <c>item|K|same kind;same kind|M|material or product</c>, in source keys, the
/// closest first and the groups in the order the page shows them. A page reads its one line, so nothing stays in memory.
/// </summary>
internal static class ItemRelations
{
    private const string ResourcePrefix = "VirtualEconomyIndex.Data.Queries.Catalogue.ItemRelations.";

    private static readonly Assembly Assembly = typeof(ItemRelations).Assembly;

    private static readonly FrozenSet<string> ResourceNames = Assembly.GetManifestResourceNames().ToFrozenSet(StringComparer.Ordinal);

    /// <summary>The groups of the item in the order of the page; empty when the game has no file or the file does not know the item.</summary>
    public static IReadOnlyList<ItemRelation> Read(string gameSlug, string sourceKey)
    {
        var resourceName = $"{ResourcePrefix}{gameSlug}.txt";
        if (!ResourceNames.Contains(resourceName))
        {
            return [];
        }

        using var reader = new StreamReader(Assembly.GetManifestResourceStream(resourceName)!);
        var start = sourceKey + "|";
        while (reader.ReadLine() is { } line)
        {
            if (line.StartsWith(start, StringComparison.Ordinal))
            {
                return Parse(line[start.Length..]);
            }
        }

        return [];
    }

    internal static IReadOnlyList<ItemRelation> Parse(string groups) =>
        [.. groups.Split('|').Chunk(2).Select(group => new ItemRelation(
            group[0] == "M" ? ItemPageRelatedItemGroup.MaterialOrProduct : ItemPageRelatedItemGroup.SameKind,
            group[1].Split(';')))];
}
