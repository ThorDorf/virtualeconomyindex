using System.Text.Json.Nodes;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Core;

public sealed class BreadcrumbListNodeBuilderTests
{
    private readonly BreadcrumbListNodeBuilder builder = new(StructuredDataTestSupport.CreateIdentifiers());

    [Fact]
    public void The_five_crumbs_of_the_playbook_produce_its_example()
    {
        var node = builder.Build(
        [
            new BreadcrumbEntry("Home", "/"),
            new BreadcrumbEntry("Counter-Strike 2", "/cs2/"),
            new BreadcrumbEntry("Rifles", "/cs2/rifles/"),
            new BreadcrumbEntry("AK-47", "/cs2/rifles/ak-47/"),
            new BreadcrumbEntry("AK-47 | Redline", null),
        ]);

        var expected = JsonNode.Parse("""
            {
              "@type": "BreadcrumbList",
              "itemListElement": [
                { "@type": "ListItem", "position": 1, "name": "Home", "item": "https://virtualeconomyindex.com/" },
                { "@type": "ListItem", "position": 2, "name": "Counter-Strike 2", "item": "https://virtualeconomyindex.com/cs2/" },
                { "@type": "ListItem", "position": 3, "name": "Rifles", "item": "https://virtualeconomyindex.com/cs2/rifles/" },
                { "@type": "ListItem", "position": 4, "name": "AK-47", "item": "https://virtualeconomyindex.com/cs2/rifles/ak-47/" },
                { "@type": "ListItem", "position": 5, "name": "AK-47 | Redline" }
              ]
            }
            """);
        Assert.True(JsonNode.DeepEquals(expected, node), node?.ToJsonString());
    }

    [Fact]
    public void An_empty_trail_returns_null()
    {
        Assert.Null(builder.Build([]));
    }

    [Fact]
    public void The_last_crumb_has_no_item_even_when_it_has_a_path()
    {
        var node = builder.Build([new BreadcrumbEntry("Home", "/"), new BreadcrumbEntry("Here", "/here/")]);
        var last = node!["itemListElement"]!.AsArray()[1]!.AsObject();
        Assert.False(last.ContainsKey("item"));
    }
}
