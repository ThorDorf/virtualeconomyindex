using System.Net;
using System.Text.Json;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist.Checks;

/// <summary>The graph of the home page holds <c>Organization</c> and <c>WebSite</c> with the site-wide <c>@id</c> values.</summary>
public sealed class HomeStructuredDataCheck(StructuredDataIdentifiers identifiers) : ILaunchCheck
{
    public const string CheckName = "HomeStructuredDataCheck";

    public string Name => CheckName;

    public async Task<LaunchCheckResult> RunAsync(HttpClient client, Uri origin, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(origin);

        using var response = await client.GetAsync(new Uri(origin, "/"), cancellationToken);
        var problems = new List<string>();
        if (response.StatusCode != HttpStatusCode.OK)
        {
            problems.Add($"/ answered {(int)response.StatusCode}");
        }
        else
        {
            var nodes = new HashSet<(string?, string?)>();
            foreach (var block in HtmlHead.JsonLdBlocks(await response.Content.ReadAsStringAsync(cancellationToken)))
            {
                using var document = JsonDocument.Parse(block);
                if (document.RootElement.TryGetProperty("@graph", out var graph))
                {
                    foreach (var node in graph.EnumerateArray())
                    {
                        nodes.Add((Text(node, "@type"), Text(node, "@id")));
                    }
                }
            }

            foreach (var (type, identifier) in new[] { ("Organization", identifiers.Organization), ("WebSite", identifiers.Website) })
            {
                if (!nodes.Contains((type, identifier)))
                {
                    problems.Add($"no {type} node with @id {identifier}");
                }
            }
        }

        return LaunchCheckResults.From(Name, problems, "Organization and WebSite are in the home page graph");
    }

    private static string? Text(JsonElement node, string propertyName) =>
        node.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
