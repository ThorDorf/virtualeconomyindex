using System.Text.Json.Nodes;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.DefinedTerm;

public interface IDefinedTermNodeBuilder
{
    /// <summary>
    /// The <c>WebPage</c> node of a glossary term page, whose main entity is the <c>DefinedTerm</c> node, followed by that
    /// <c>DefinedTerm</c> node.
    /// </summary>
    IReadOnlyList<JsonObject> Build(PageMetadata metadata, string term, string shortDefinition, string glossaryHubPath = "/glossary/");
}
