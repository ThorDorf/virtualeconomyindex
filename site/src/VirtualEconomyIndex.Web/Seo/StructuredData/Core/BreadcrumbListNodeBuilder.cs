using System.Text.Json.Nodes;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Core;

public sealed class BreadcrumbListNodeBuilder(StructuredDataIdentifiers identifiers)
{
    /// <summary>Returns <see langword="null"/> for an empty trail.</summary>
    public JsonObject? Build(IReadOnlyList<BreadcrumbEntry> breadcrumb)
    {
        ArgumentNullException.ThrowIfNull(breadcrumb);
        if (breadcrumb.Count == 0)
        {
            return null;
        }

        var elements = new JsonArray();
        for (var index = 0; index < breadcrumb.Count; index++)
        {
            var entry = breadcrumb[index];
            var element = new JsonObject
            {
                ["@type"] = "ListItem",
                ["position"] = index + 1,
                ["name"] = entry.Text,
            };

            if (entry.Path is not null && index < breadcrumb.Count - 1)
            {
                element["item"] = identifiers.ForPage(entry.Path);
            }

            elements.Add(element);
        }

        return new JsonObject
        {
            ["@type"] = "BreadcrumbList",
            ["itemListElement"] = elements,
        };
    }
}
