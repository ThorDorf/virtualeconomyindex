using System.Text.Json.Nodes;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Product;

public interface IProductNodeBuilder
{
    /// <summary>The <c>WebPage</c> node of a multi-variant item page. It never carries a <c>Product</c> or a <c>mainEntity</c>.</summary>
    IReadOnlyList<JsonObject> BuildForItemPage(PageMetadata metadata, string description);

    /// <summary>
    /// The <c>WebPage</c> and <c>Product</c> nodes of <paramref name="facts"/>, or only the <c>WebPage</c> node when there is no price.
    /// Applies no gate on the index state or the configured mode.
    /// </summary>
    IReadOnlyList<JsonObject> BuildProductNodes(PageMetadata metadata, ProductFacts facts);

    /// <summary>Like <see cref="BuildProductNodes"/>, but only for an indexable page that the configured mode allows.</summary>
    IReadOnlyList<JsonObject> BuildForVariantPage(PageMetadata metadata, ProductFacts facts);
}
