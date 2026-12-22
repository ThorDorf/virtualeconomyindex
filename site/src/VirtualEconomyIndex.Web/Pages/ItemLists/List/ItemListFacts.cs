using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Group;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>The price figures of a list that was read whole; items without a reference price are left out.</summary>
public static class ItemListFacts
{
    /// <summary>The facts of the group summary. The 30-day change of the median is not known, so it stays <c>null</c>.</summary>
    public static GroupSummaryFacts From(string groupName, IReadOnlyList<ItemListItemReadModel> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var priced = items
            .Where(item => item.ReferencePrice is not null)
            .OrderBy(item => item.ReferencePrice!.Amount)
            .ThenBy(item => item.Name, StringComparer.Ordinal)
            .ToList();
        if (priced.Count == 0)
        {
            return new GroupSummaryFacts(groupName);
        }

        var middle = priced.Count / 2;
        var median = priced.Count % 2 == 1
            ? priced[middle].ReferencePrice!.Amount
            : (priced[middle - 1].ReferencePrice!.Amount + priced[middle].ReferencePrice!.Amount) / 2m;

        return new GroupSummaryFacts(
            groupName,
            priced.Count,
            median,
            priced[0].Name,
            priced[0].ReferencePrice!.Amount,
            priced[^1].Name,
            priced[^1].ReferencePrice!.Amount);
    }

    /// <summary>A number that stays the same for a path, so a page keeps its wording (playbook section 3.4).</summary>
    public static long StableIdentifier(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var hash = 14695981039346656037UL;
        foreach (var character in path)
        {
            hash = unchecked((hash ^ character) * 1099511628211UL);
        }

        return (long)(hash >> 1);
    }
}
