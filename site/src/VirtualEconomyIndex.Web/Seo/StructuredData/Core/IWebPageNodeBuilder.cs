using System.Text.Json.Nodes;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Core;

public interface IWebPageNodeBuilder
{
    /// <summary>Builds the <c>WebPage</c> node (or another page type named by <paramref name="type"/>) of the page.</summary>
    JsonObject Build(PageMetadata metadata, string? mainEntityIdentifier = null, string? description = null, string type = "WebPage");
}
