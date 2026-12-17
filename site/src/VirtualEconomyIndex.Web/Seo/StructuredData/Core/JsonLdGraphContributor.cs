using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Core;

/// <summary>
/// Writes the one JSON-LD <c>@graph</c> of a page: its breadcrumb and the nodes the page task added. Types and properties
/// whose rich results are retired or that the site has no right to (playbook 5.1 and 5.8) are removed and logged.
/// </summary>
public sealed partial class JsonLdGraphContributor : ISeoHeadContributor
{
    public const int ContributorOrder = 300;

    private static readonly string[] ForbiddenTypes = ["FAQPage", "HowTo", "SoftwareApplication"];
    private static readonly string[] ForbiddenProperties = ["potentialAction", "review", "aggregateRating"];

    private readonly BreadcrumbListNodeBuilder breadcrumbListNodeBuilder;
    private readonly ILogger<JsonLdGraphContributor> logger;

    public JsonLdGraphContributor(BreadcrumbListNodeBuilder breadcrumbListNodeBuilder, ILogger<JsonLdGraphContributor> logger)
    {
        this.breadcrumbListNodeBuilder = breadcrumbListNodeBuilder;
        this.logger = logger;
    }

    public int Order => ContributorOrder;

    public void Contribute(PageMetadata metadata, HttpContext httpContext, IHtmlContentBuilder output)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(output);

        var nodes = new List<JsonObject>();
        if (breadcrumbListNodeBuilder.Build(metadata.Breadcrumb) is { } breadcrumbNode)
        {
            nodes.Add(breadcrumbNode);
        }

        foreach (var node in metadata.StructuredData)
        {
            nodes.Add((JsonObject)node.DeepClone());
        }

        var removed = new List<string>();
        var graph = new JsonArray();
        foreach (var node in nodes)
        {
            if (HasForbiddenType(node))
            {
                removed.Add("@type " + node["@type"]?.ToJsonString());
                continue;
            }

            RemoveForbiddenProperties(node, removed);
            graph.Add(node);
        }

        if (removed.Count > 0)
        {
            LogForbiddenRemoved(logger, metadata.CanonicalPath, string.Join(", ", removed));
        }

        if (graph.Count == 0)
        {
            return;
        }

        var document = new JsonObject
        {
            ["@context"] = "https://schema.org",
            ["@graph"] = graph,
        };

        output.AppendHtml("<script type=\"application/ld+json\">")
            .AppendHtml(document.ToJsonString(new JsonSerializerOptions()))
            .AppendHtml("</script>\n");
    }

    private static bool HasForbiddenType(JsonObject node)
    {
        return node["@type"] switch
        {
            JsonValue value when value.TryGetValue<string>(out var text) => ForbiddenTypes.Contains(text, StringComparer.Ordinal),
            JsonArray array => array.Any(item => item is JsonValue value
                && value.TryGetValue<string>(out var text)
                && ForbiddenTypes.Contains(text, StringComparer.Ordinal)),
            _ => false,
        };
    }

    private static void RemoveForbiddenProperties(JsonNode? node, List<string> removed)
    {
        switch (node)
        {
            case JsonObject jsonObject:
                foreach (var property in ForbiddenProperties)
                {
                    if (jsonObject.Remove(property))
                    {
                        removed.Add(property);
                    }
                }

                foreach (var child in jsonObject.Select(pair => pair.Value).ToList())
                {
                    RemoveForbiddenProperties(child, removed);
                }

                break;
            case JsonArray jsonArray:
                foreach (var child in jsonArray)
                {
                    RemoveForbiddenProperties(child, removed);
                }

                break;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Forbidden structured data removed from page {PagePath}: {Removed}")]
    private static partial void LogForbiddenRemoved(ILogger logger, string pagePath, string removed);
}
