using System.Text.Json.Nodes;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.DefinedTerm;

public sealed class DefinedTermNodeBuilder(
    IWebPageNodeBuilder webPageNodeBuilder,
    StructuredDataIdentifiers identifiers) : IDefinedTermNodeBuilder
{
    private const string TermFragment = "term";

    public IReadOnlyList<JsonObject> Build(PageMetadata metadata, string term, string shortDefinition, string glossaryHubPath = "/glossary/")
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentException.ThrowIfNullOrWhiteSpace(term);
        ArgumentException.ThrowIfNullOrWhiteSpace(shortDefinition);
        ArgumentException.ThrowIfNullOrEmpty(glossaryHubPath);

        var termIdentifier = identifiers.ForFragment(metadata.CanonicalPath, TermFragment);

        var webPage = webPageNodeBuilder.Build(metadata, mainEntityIdentifier: termIdentifier);

        var definedTerm = new JsonObject
        {
            ["@type"] = "DefinedTerm",
            ["@id"] = termIdentifier,
            ["name"] = term,
            ["description"] = shortDefinition,
            ["inDefinedTermSet"] = identifiers.ForPage(glossaryHubPath),
        };

        return [webPage, definedTerm];
    }
}
