using System.Text.Json.Nodes;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Core;

public sealed class WebPageNodeBuilder(StructuredDataIdentifiers identifiers) : IWebPageNodeBuilder
{
    public JsonObject Build(PageMetadata metadata, string? mainEntityIdentifier = null, string? description = null, string type = "WebPage")
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentException.ThrowIfNullOrEmpty(type);

        var url = identifiers.ForPage(metadata.CanonicalPath);
        var node = new JsonObject
        {
            ["@type"] = type,
            ["@id"] = url,
            ["url"] = url,
            ["name"] = metadata.Title,
        };

        if (description is not null)
        {
            node["description"] = description;
        }

        if (metadata.ContentModifiedAtUtc is { } modifiedAtUtc)
        {
            node["dateModified"] = JsonLdFormats.Instant(modifiedAtUtc);
        }

        node["isPartOf"] = new JsonObject { ["@id"] = identifiers.Website };

        if (mainEntityIdentifier is not null)
        {
            node["mainEntity"] = new JsonObject { ["@id"] = mainEntityIdentifier };
        }

        return node;
    }
}
