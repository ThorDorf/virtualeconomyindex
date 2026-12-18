using System.Text.Json.Nodes;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

public sealed class ItemListNodeBuilder(StructuredDataIdentifiers identifiers, IWebPageNodeBuilder webPageNodeBuilder) : IItemListNodeBuilder
{
    /// <summary>The number of rows a list page shows, and so the most <c>ListItem</c> nodes it describes (playbook 5.1).</summary>
    public const int MaximumListItemCount = 50;

    public IReadOnlyList<JsonObject> Build(PageMetadata metadata, string listName, int totalItemCount, IReadOnlyList<ItemListEntry> shownEntries, int firstPosition = 1)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(listName);
        ArgumentNullException.ThrowIfNull(shownEntries);
        ArgumentOutOfRangeException.ThrowIfNegative(totalItemCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(firstPosition, 1);

        var itemListIdentifier = identifiers.ForFragment(metadata.CanonicalPath, "items");
        var webPageNode = webPageNodeBuilder.Build(metadata, mainEntityIdentifier: itemListIdentifier, type: "CollectionPage");

        var elements = new JsonArray();
        var shownCount = Math.Min(shownEntries.Count, MaximumListItemCount);
        for (var index = 0; index < shownCount; index++)
        {
            var entry = shownEntries[index];
            elements.Add(new JsonObject
            {
                ["@type"] = "ListItem",
                ["position"] = firstPosition + index,
                ["url"] = identifiers.ForPage(entry.Path),
                ["name"] = entry.Name,
            });
        }

        var itemListNode = new JsonObject
        {
            ["@type"] = "ItemList",
            ["@id"] = itemListIdentifier,
            ["name"] = listName,
            ["numberOfItems"] = totalItemCount,
            ["itemListElement"] = elements,
        };

        return [webPageNode, itemListNode];
    }
}
