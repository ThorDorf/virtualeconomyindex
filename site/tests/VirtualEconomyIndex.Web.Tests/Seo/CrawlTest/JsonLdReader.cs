using System.Text.Json;
using System.Text.Json.Nodes;
using AngleSharp.Html.Dom;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>Reads the JSON-LD of a page for the checks. Text that is not valid JSON gives no nodes here; <see cref="CommonChecks.StructuredData"/> reports it.</summary>
internal static class JsonLdReader
{
    public const string ScriptSelector = "script[type='application/ld+json']";

    /// <summary>The nodes at the top level of every script: the entries of <c>@graph</c>, or the object itself.</summary>
    public static IReadOnlyList<JsonObject> TopLevelNodes(IHtmlDocument document)
    {
        var nodes = new List<JsonObject>();
        foreach (var script in document.QuerySelectorAll(ScriptSelector))
        {
            if (!TryParse(script.TextContent, out var root))
            {
                continue;
            }

            if (root is JsonObject graphOwner && graphOwner["@graph"] is JsonArray graph)
            {
                nodes.AddRange(graph.OfType<JsonObject>());
            }
            else if (root is JsonObject single)
            {
                nodes.Add(single);
            }
        }

        return nodes;
    }

    /// <summary>Every object of the page's JSON-LD at any depth.</summary>
    public static IEnumerable<JsonObject> AllObjects(IHtmlDocument document) => TopLevelNodes(document).SelectMany(SelfAndDescendants);

    public static IEnumerable<JsonObject> SelfAndDescendants(JsonNode? node) => node switch
    {
        JsonObject jsonObject => jsonObject.SelectMany(property => SelfAndDescendants(property.Value)).Prepend(jsonObject),
        JsonArray array => array.SelectMany(SelfAndDescendants),
        _ => [],
    };

    public static bool HasType(JsonObject node, string type) => Types(node).Contains(type, StringComparer.Ordinal);

    public static IEnumerable<string> Types(JsonObject node) => node["@type"] switch
    {
        JsonArray array => array.Select(Text).OfType<string>(),
        var single => Text(single) is { } text ? [text] : [],
    };

    /// <summary>The value as text; <c>null</c> when it is missing, an object or an array.</summary>
    public static string? Text(JsonNode? node) => node is JsonValue value ? value.ToString() : null;

    public static bool TryParse(string text, out JsonNode? root)
    {
        try
        {
            root = JsonNode.Parse(text);
            return true;
        }
        catch (JsonException)
        {
            root = null;
            return false;
        }
    }
}
