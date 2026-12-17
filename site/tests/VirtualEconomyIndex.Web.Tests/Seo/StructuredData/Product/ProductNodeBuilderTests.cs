using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;
using VirtualEconomyIndex.Web.Seo.StructuredData.Product;
using VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Product;

public sealed class ProductNodeBuilderTests
{
    private const string VariantPath = "/cs2/items/ak-47-redline/field-tested/";
    private const string OtherPath = "/cs2/items/ak-47-redline/minimal-wear/";

    private static ProductNodeBuilder CreateBuilder(ProductMarkupMode mode = ProductMarkupMode.TestBatch, params string[] testBatchPaths)
    {
        var identifiers = StructuredDataTestSupport.CreateIdentifiers();
        var absoluteUrlBuilder = new AbsoluteUrlBuilder(Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" }));
        var options = Options.Create(new ProductMarkupOptions { Mode = mode, TestBatchPaths = testBatchPaths.ToList() });
        return new ProductNodeBuilder(new WebPageNodeBuilder(identifiers), identifiers, absoluteUrlBuilder, options);
    }

    private static PageMetadata CreateMetadata(string path = VariantPath, IndexState indexState = IndexState.Indexable) => new()
    {
        Title = "AK-47 | Redline (Field-Tested) Price and Chart (CS2)",
        CanonicalPath = path,
        IndexState = indexState,
        ContentModifiedAtUtc = new DateTime(2027, 3, 14, 0, 10, 0, DateTimeKind.Utc),
    };

    private static ProductFacts CreateFacts(
        string path = VariantPath,
        decimal? lowestPrice = 28.90m,
        decimal? highestPrice = 33.75m,
        int offerCount = 1240) => new(
        "AK-47 | Redline (Field-Tested)",
        "AK-47 | Redline (Field-Tested) is a Classified rifle skin for Counter-Strike 2 from The Phoenix Collection, priced on 14 marketplaces.",
        "/images/cs2/items/ak-47-redline.webp",
        path,
        ["Counter-Strike 2", "Rifles", "AK-47"],
        [
            new("Rarity", "Classified"),
            new("Exterior", "Field-Tested"),
            new("Collection", "The Phoenix Collection"),
        ],
        lowestPrice,
        highestPrice,
        offerCount);

    [Fact]
    public void Product_nodes_equal_the_variant_example_of_the_playbook()
    {
        var nodes = CreateBuilder().BuildProductNodes(CreateMetadata(), CreateFacts());

        var expected = JsonNode.Parse("""
            [
              {
                "@type": "WebPage",
                "@id": "https://virtualeconomyindex.com/cs2/items/ak-47-redline/field-tested/",
                "url": "https://virtualeconomyindex.com/cs2/items/ak-47-redline/field-tested/",
                "name": "AK-47 | Redline (Field-Tested) Price and Chart (CS2)",
                "dateModified": "2027-03-14T00:10:00Z",
                "isPartOf": { "@id": "https://virtualeconomyindex.com/#website" },
                "mainEntity": { "@id": "https://virtualeconomyindex.com/cs2/items/ak-47-redline/field-tested/#product" }
              },
              {
                "@type": "Product",
                "@id": "https://virtualeconomyindex.com/cs2/items/ak-47-redline/field-tested/#product",
                "name": "AK-47 | Redline (Field-Tested)",
                "description": "AK-47 | Redline (Field-Tested) is a Classified rifle skin for Counter-Strike 2 from The Phoenix Collection, priced on 14 marketplaces.",
                "image": "https://virtualeconomyindex.com/images/cs2/items/ak-47-redline.webp",
                "url": "https://virtualeconomyindex.com/cs2/items/ak-47-redline/field-tested/",
                "category": "Counter-Strike 2 > Rifles > AK-47",
                "additionalProperty": [
                  { "@type": "PropertyValue", "name": "Rarity", "value": "Classified" },
                  { "@type": "PropertyValue", "name": "Exterior", "value": "Field-Tested" },
                  { "@type": "PropertyValue", "name": "Collection", "value": "The Phoenix Collection" }
                ],
                "offers": {
                  "@type": "AggregateOffer",
                  "priceCurrency": "USD",
                  "lowPrice": "28.90",
                  "highPrice": "33.75",
                  "offerCount": 1240
                }
              }
            ]
            """);
        Assert.True(JsonNode.DeepEquals(expected, new JsonArray(nodes.Select(node => (JsonNode?)node.DeepClone()).ToArray())), nodes[1].ToJsonString());
    }

    [Theory]
    [InlineData(null, 5)]
    [InlineData(10.00, 0)]
    public void Without_a_price_or_a_listing_only_the_web_page_node_is_returned(double? lowestPrice, int offerCount)
    {
        var nodes = CreateBuilder().BuildProductNodes(
            CreateMetadata(),
            CreateFacts(lowestPrice: (decimal?)lowestPrice, highestPrice: (decimal?)lowestPrice, offerCount: offerCount));

        var node = Assert.Single(nodes);
        Assert.Equal("WebPage", (string?)node["@type"]);
        Assert.False(node.ContainsKey("mainEntity"));
    }

    [Fact]
    public void One_marketplace_still_gives_an_aggregate_offer_with_an_offer_count_of_one()
    {
        var nodes = CreateBuilder().BuildProductNodes(CreateMetadata(), CreateFacts(lowestPrice: 11.42m, highestPrice: 11.42m, offerCount: 1));

        var offers = nodes[1]["offers"]!;
        Assert.Equal("AggregateOffer", (string?)offers["@type"]);
        Assert.Equal(1, (int?)offers["offerCount"]);
    }

    [Fact]
    public void Prices_are_strings_with_two_decimals_and_the_offer_count_is_a_number()
    {
        var nodes = CreateBuilder().BuildProductNodes(CreateMetadata(), CreateFacts(lowestPrice: 11.42m, highestPrice: 12m, offerCount: 3));

        var serialised = nodes[1]["offers"]!.ToJsonString();
        Assert.Contains("\"lowPrice\":\"11.42\"", serialised, StringComparison.Ordinal);
        Assert.Contains("\"highPrice\":\"12.00\"", serialised, StringComparison.Ordinal);
        Assert.Contains("\"offerCount\":3", serialised, StringComparison.Ordinal);
    }

    [Fact]
    public void The_highest_price_falls_back_to_the_lowest_price()
    {
        var nodes = CreateBuilder().BuildProductNodes(CreateMetadata(), CreateFacts(lowestPrice: 4.5m, highestPrice: null));
        Assert.Equal("4.50", (string?)nodes[1]["offers"]!["highPrice"]);
    }

    [Fact]
    public void The_currency_is_always_united_states_dollars()
    {
        var nodes = CreateBuilder().BuildProductNodes(CreateMetadata(), CreateFacts());
        Assert.Equal("USD", (string?)nodes[1]["offers"]!["priceCurrency"]);
    }

    [Fact]
    public void Empty_properties_are_left_out_and_forbidden_properties_are_never_written()
    {
        var facts = CreateFacts() with { Properties = [] };
        var product = CreateBuilder().BuildProductNodes(CreateMetadata(), facts)[1];

        Assert.False(product.ContainsKey("additionalProperty"));
        foreach (var forbidden in new[] { "review", "aggregateRating", "brand" })
        {
            Assert.False(product.ContainsKey(forbidden));
        }

        Assert.Equal("AggregateOffer", (string?)product["offers"]!["@type"]);
    }

    [Fact]
    public void The_item_page_has_no_product_and_no_main_entity()
    {
        var nodes = CreateBuilder(ProductMarkupMode.All).BuildForItemPage(CreateMetadata("/cs2/items/ak-47-redline/"), "AK-47 | Redline is a rifle skin.");

        var node = Assert.Single(nodes);
        Assert.Equal("WebPage", (string?)node["@type"]);
        Assert.Equal("AK-47 | Redline is a rifle skin.", (string?)node["description"]);
        Assert.All(nodes, each =>
        {
            Assert.NotEqual("Product", (string?)each["@type"]);
            Assert.False(each.ContainsKey("mainEntity"));
        });
    }

    [Theory]
    [InlineData(ProductMarkupMode.None, VariantPath, false)]
    [InlineData(ProductMarkupMode.TestBatch, VariantPath, true)]
    [InlineData(ProductMarkupMode.TestBatch, OtherPath, false)]
    [InlineData(ProductMarkupMode.All, VariantPath, true)]
    [InlineData(ProductMarkupMode.All, OtherPath, true)]
    public void A_variant_page_emits_the_product_by_mode_and_batch(ProductMarkupMode mode, string path, bool expectProduct)
    {
        var builder = CreateBuilder(mode, VariantPath);
        var nodes = builder.BuildForVariantPage(CreateMetadata(path), CreateFacts(path));
        Assert.Equal(expectProduct ? 2 : 1, nodes.Count);
        Assert.Equal(expectProduct, nodes.Any(node => (string?)node["@type"] == "Product"));
    }

    [Theory]
    [InlineData(ProductMarkupMode.TestBatch)]
    [InlineData(ProductMarkupMode.All)]
    public void A_variant_page_that_is_not_indexable_gets_one_node(ProductMarkupMode mode)
    {
        var builder = CreateBuilder(mode, VariantPath);
        foreach (var state in new[] { IndexState.NoIndex, IndexState.Hidden })
        {
            var nodes = builder.BuildForVariantPage(CreateMetadata(indexState: state), CreateFacts());
            var node = Assert.Single(nodes);
            Assert.False(node.ContainsKey("mainEntity"));
        }
    }

    [Fact]
    public void The_batch_comparison_is_ordinal()
    {
        var builder = CreateBuilder(ProductMarkupMode.TestBatch, VariantPath.ToUpperInvariant());
        Assert.Single(builder.BuildForVariantPage(CreateMetadata(), CreateFacts()));
    }

    [Fact]
    public void The_default_configuration_emits_no_product()
    {
        var section = JsonNode.Parse(File.ReadAllText(ConfigurationFragmentPath()))!["StructuredData"]!["VariantProduct"]!;
        var values = new Dictionary<string, string?>
        {
            [$"{ProductMarkupOptions.SectionName}:Mode"] = (string?)section["Mode"],
        };
        var paths = section["TestBatchPaths"]!.AsArray();
        for (var index = 0; index < paths.Count; index++)
        {
            values[$"{ProductMarkupOptions.SectionName}:TestBatchPaths:{index}"] = (string?)paths[index];
        }

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        services.AddSingleton(Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" }));
        services.AddSingleton<IAbsoluteUrlBuilder, AbsoluteUrlBuilder>();
        services.AddStructuredDataCore(configuration);
        services.AddStructuredDataProduct(configuration);
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<ProductMarkupOptions>>().Value;
        Assert.Equal(ProductMarkupMode.TestBatch, options.Mode);
        Assert.Empty(options.TestBatchPaths);

        var nodes = provider.GetRequiredService<IProductNodeBuilder>().BuildForVariantPage(CreateMetadata(), CreateFacts());
        Assert.Single(nodes);
    }

    private static string ConfigurationFragmentPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "VirtualEconomyIndex.Web", "Configuration", "Web.SeoProductStructuredData.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("Web.SeoProductStructuredData.json was not found above the test output folder.");
    }
}
