using System.Text.Json.Nodes;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Core;

public sealed class WebPageNodeBuilderTests
{
    private readonly WebPageNodeBuilder builder = new(StructuredDataTestSupport.CreateIdentifiers());

    [Fact]
    public void The_node_equals_the_item_page_example_of_the_playbook()
    {
        var metadata = new PageMetadata
        {
            Title = "AK-47 | Redline Price, Chart and Markets (CS2)",
            CanonicalPath = "/cs2/items/ak-47-redline/",
            ContentModifiedAtUtc = new DateTime(2027, 3, 14, 0, 10, 0, DateTimeKind.Utc),
        };

        var node = builder.Build(
            metadata,
            description: "AK-47 | Redline is a Classified rifle skin for Counter-Strike 2 from The Phoenix Collection, priced on 14 marketplaces.");

        var expected = JsonNode.Parse("""
            {
              "@type": "WebPage",
              "@id": "https://virtualeconomyindex.com/cs2/items/ak-47-redline/",
              "url": "https://virtualeconomyindex.com/cs2/items/ak-47-redline/",
              "name": "AK-47 | Redline Price, Chart and Markets (CS2)",
              "description": "AK-47 | Redline is a Classified rifle skin for Counter-Strike 2 from The Phoenix Collection, priced on 14 marketplaces.",
              "dateModified": "2027-03-14T00:10:00Z",
              "isPartOf": { "@id": "https://virtualeconomyindex.com/#website" }
            }
            """);
        Assert.True(JsonNode.DeepEquals(expected, node), node.ToJsonString());
    }

    [Fact]
    public void Optional_properties_are_left_out_when_not_given()
    {
        var node = builder.Build(new PageMetadata { Title = "Tools", CanonicalPath = "/tools/" });
        Assert.False(node.ContainsKey("description"));
        Assert.False(node.ContainsKey("dateModified"));
        Assert.False(node.ContainsKey("mainEntity"));
    }

    [Fact]
    public void The_main_entity_and_type_are_written_when_given()
    {
        var node = builder.Build(
            new PageMetadata { Title = "Case", CanonicalPath = "/cs2/cases/x/" },
            mainEntityIdentifier: "https://virtualeconomyindex.com/cs2/cases/x/#product",
            type: "CollectionPage");
        Assert.Equal("CollectionPage", (string?)node["@type"]);
        Assert.Equal("https://virtualeconomyindex.com/cs2/cases/x/#product", (string?)node["mainEntity"]!["@id"]);
    }
}
