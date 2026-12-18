using System.Text.Json.Nodes;
using VirtualEconomyIndex.Web.Seo.StructuredData.Product;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Case;

public interface ICaseNodeBuilder
{
    /// <summary>
    /// The <c>WebPage</c> and <c>Product</c> nodes of an indexable case page that the configured mode allows and whose
    /// description and properties hold no forbidden word; otherwise only the <c>WebPage</c> node.
    /// </summary>
    IReadOnlyList<JsonObject> Build(PageMetadata metadata, string caseSlug, ProductFacts facts);
}
