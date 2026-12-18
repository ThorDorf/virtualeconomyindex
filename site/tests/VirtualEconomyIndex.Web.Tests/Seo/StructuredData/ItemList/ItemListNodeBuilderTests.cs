using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

namespace VirtualEconomyIndex.Web.Tests.Seo.StructuredData.ItemList;

public sealed class ItemListNodeBuilderTests
{
    private static readonly StructuredDataIdentifiers Identifiers = new(
        new AbsoluteUrlBuilder(Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" })));

    private readonly ItemListNodeBuilder builder = new(Identifiers, new WebPageNodeBuilder(Identifiers));

    [Fact]
    public void Three_entries_produce_a_collection_page_and_an_item_list()
    {
        var nodes = builder.Build(
            new PageMetadata { Title = "Rifles | CS2 Prices", CanonicalPath = "/cs2/rifles/" },
            "Rifles",
            3,
            [
                new ItemListEntry("AK-47 | Redline", "/cs2/items/ak-47-redline/"),
                new ItemListEntry("M4A4 | Howl", "/cs2/items/m4a4-howl/"),
                new ItemListEntry("AWP | Asiimov", "/cs2/items/awp-asiimov/"),
            ]);

        var expectedCollectionPage = JsonNode.Parse("""
            {
              "@type": "CollectionPage",
              "@id": "https://virtualeconomyindex.com/cs2/rifles/",
              "url": "https://virtualeconomyindex.com/cs2/rifles/",
              "name": "Rifles | CS2 Prices",
              "isPartOf": { "@id": "https://virtualeconomyindex.com/#website" },
              "mainEntity": { "@id": "https://virtualeconomyindex.com/cs2/rifles/#items" }
            }
            """);
        var expectedItemList = JsonNode.Parse("""
            {
              "@type": "ItemList",
              "@id": "https://virtualeconomyindex.com/cs2/rifles/#items",
              "name": "Rifles",
              "numberOfItems": 3,
              "itemListElement": [
                { "@type": "ListItem", "position": 1, "url": "https://virtualeconomyindex.com/cs2/items/ak-47-redline/", "name": "AK-47 | Redline" },
                { "@type": "ListItem", "position": 2, "url": "https://virtualeconomyindex.com/cs2/items/m4a4-howl/", "name": "M4A4 | Howl" },
                { "@type": "ListItem", "position": 3, "url": "https://virtualeconomyindex.com/cs2/items/awp-asiimov/", "name": "AWP | Asiimov" }
              ]
            }
            """);

        Assert.Equal(2, nodes.Count);
        Assert.True(JsonNode.DeepEquals(expectedCollectionPage, nodes[0]), nodes[0].ToJsonString());
        Assert.True(JsonNode.DeepEquals(expectedItemList, nodes[1]), nodes[1].ToJsonString());
    }

    [Fact]
    public void At_most_fifty_entries_are_listed_while_the_count_is_the_total()
    {
        var entries = Enumerable.Range(1, 150)
            .Select(number => new ItemListEntry($"Item {number}", $"/cs2/items/item-{number}/"))
            .ToList();

        var itemList = builder.Build(new PageMetadata { Title = "All", CanonicalPath = "/cs2/all-items/" }, "All", 150, entries)[1];

        Assert.Equal(150, (int)itemList["numberOfItems"]!);
        var elements = itemList["itemListElement"]!.AsArray();
        Assert.Equal(50, elements.Count);
        Assert.Equal("Item 50", (string?)elements[49]!["name"]);
    }

    [Fact]
    public void Page_two_starts_at_position_fifty_one_and_its_collection_page_carries_the_page_query()
    {
        var nodes = builder.Build(
            new PageMetadata { Title = "Rifles - Page 2", CanonicalPath = "/cs2/rifles/?page=2", PageNumber = 2 },
            "Rifles",
            120,
            [new ItemListEntry("Item 51", "/cs2/items/item-51/"), new ItemListEntry("Item 52", "/cs2/items/item-52/")],
            firstPosition: 51);

        Assert.Equal("https://virtualeconomyindex.com/cs2/rifles/?page=2", (string?)nodes[0]["@id"]);
        Assert.Equal("https://virtualeconomyindex.com/cs2/rifles/?page=2#items", (string?)nodes[0]["mainEntity"]!["@id"]);
        Assert.Equal("https://virtualeconomyindex.com/cs2/rifles/?page=2#items", (string?)nodes[1]["@id"]);

        var elements = nodes[1]["itemListElement"]!.AsArray();
        Assert.Equal(51, (int)elements[0]!["position"]!);
        Assert.Equal(52, (int)elements[1]!["position"]!);
    }

    [Fact]
    public void An_empty_list_has_zero_items_and_an_empty_array()
    {
        var itemList = builder.Build(new PageMetadata { Title = "Movers", CanonicalPath = "/cs2/movers/losers/" }, "Losers", 0, [])[1];

        Assert.Equal(0, (int)itemList["numberOfItems"]!);
        Assert.Empty(itemList["itemListElement"]!.AsArray());
    }

    [Fact]
    public void A_negative_total_or_a_position_below_one_is_rejected()
    {
        var metadata = new PageMetadata { Title = "X", CanonicalPath = "/x/" };
        Assert.Throws<ArgumentOutOfRangeException>(() => builder.Build(metadata, "X", -1, []));
        Assert.Throws<ArgumentOutOfRangeException>(() => builder.Build(metadata, "X", 0, [], firstPosition: 0));
    }
}
