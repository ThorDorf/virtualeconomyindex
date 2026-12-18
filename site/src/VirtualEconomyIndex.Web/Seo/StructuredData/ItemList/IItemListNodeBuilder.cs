using System.Text.Json.Nodes;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

public interface IItemListNodeBuilder
{
    /// <summary>
    /// The <c>CollectionPage</c> node and the <c>ItemList</c> node of a list page. The list holds at most the first 50 of
    /// <paramref name="shownEntries"/>; <paramref name="firstPosition"/> is the position of the first of them (51 on page 2).
    /// </summary>
    IReadOnlyList<JsonObject> Build(PageMetadata metadata, string listName, int totalItemCount, IReadOnlyList<ItemListEntry> shownEntries, int firstPosition = 1);
}
