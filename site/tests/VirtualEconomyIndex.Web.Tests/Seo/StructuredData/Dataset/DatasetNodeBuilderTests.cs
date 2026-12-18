using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;
using VirtualEconomyIndex.Web.Seo.StructuredData.Dataset;
using VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Dataset;

public sealed class DatasetNodeBuilderTests
{
    private const string IndexPath = "/indexes/cs2-100/";
    private const string DownloadUrl = "https://virtualeconomyindex.com/api/v1/indexes/cs2-100/history.csv";

    private static readonly DatasetNodeBuilder Builder = CreateBuilder();

    private static DatasetNodeBuilder CreateBuilder()
    {
        var identifiers = StructuredDataTestSupport.CreateIdentifiers();
        var absoluteUrlBuilder = new AbsoluteUrlBuilder(
            Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" }));
        return new DatasetNodeBuilder(new WebPageNodeBuilder(identifiers), identifiers, absoluteUrlBuilder);
    }

    private static PageMetadata CreateMetadata() => new()
    {
        Title = "VEI CS2 100: Value Today, Chart and Constituents",
        CanonicalPath = IndexPath,
        ContentModifiedAtUtc = new DateTime(2027, 3, 14, 0, 10, 0, DateTimeKind.Utc),
    };

    private static DatasetFacts CreateFacts(string? downloadUrl = DownloadUrl, DateOnly? firstDate = null) => new(
        "VEI CS2 100",
        "Daily closing value of the VEI CS2 100, an index of 100 Counter-Strike 2 skins weighted by listed market capitalisation, calculated from prices on multiple marketplaces.",
        IndexPath,
        firstDate ?? new DateOnly(2027, 1, 1),
        "Index value in United States dollars",
        "/methodology/cs2-100/",
        downloadUrl);

    [Fact]
    public void Nodes_equal_the_index_page_example_of_the_playbook()
    {
        var nodes = Builder.Build(CreateMetadata(), CreateFacts());

        var expected = JsonNode.Parse("""
            [
              {
                "@type": "WebPage",
                "@id": "https://virtualeconomyindex.com/indexes/cs2-100/",
                "url": "https://virtualeconomyindex.com/indexes/cs2-100/",
                "name": "VEI CS2 100: Value Today, Chart and Constituents",
                "dateModified": "2027-03-14T00:10:00Z",
                "isPartOf": { "@id": "https://virtualeconomyindex.com/#website" },
                "mainEntity": { "@id": "https://virtualeconomyindex.com/indexes/cs2-100/#dataset" }
              },
              {
                "@type": "Dataset",
                "@id": "https://virtualeconomyindex.com/indexes/cs2-100/#dataset",
                "name": "VEI CS2 100",
                "description": "Daily closing value of the VEI CS2 100, an index of 100 Counter-Strike 2 skins weighted by listed market capitalisation, calculated from prices on multiple marketplaces.",
                "url": "https://virtualeconomyindex.com/indexes/cs2-100/",
                "creator": { "@id": "https://virtualeconomyindex.com/#organization" },
                "license": "https://virtualeconomyindex.com/legal/terms/",
                "isAccessibleForFree": true,
                "temporalCoverage": "2027-01-01/..",
                "dateModified": "2027-03-14T00:10:00Z",
                "variableMeasured": "Index value in United States dollars",
                "measurementTechnique": "https://virtualeconomyindex.com/methodology/cs2-100/",
                "distribution": {
                  "@type": "DataDownload",
                  "encodingFormat": "text/csv",
                  "contentUrl": "https://virtualeconomyindex.com/api/v1/indexes/cs2-100/history.csv"
                }
              }
            ]
            """);
        Assert.True(JsonNode.DeepEquals(expected, new JsonArray(nodes.Select(node => (JsonNode?)node.DeepClone()).ToArray())), nodes.ToString());
    }

    [Fact]
    public void Temporal_coverage_of_1_January_2027_is_open_ended_from_that_day()
    {
        var dataset = Builder.Build(CreateMetadata(), CreateFacts(firstDate: new DateOnly(2027, 1, 1)))[1];

        Assert.Equal("2027-01-01/..", (string?)dataset["temporalCoverage"]);
    }

    [Fact]
    public void No_distribution_is_written_when_there_is_no_download()
    {
        var dataset = Builder.Build(CreateMetadata(), CreateFacts(downloadUrl: null))[1];

        Assert.False(dataset.ContainsKey("distribution"));
        Assert.Equal("Dataset", (string?)dataset["@type"]);
    }

    [Fact]
    public void Measurement_technique_is_left_out_when_there_is_no_methodology_page()
    {
        var facts = CreateFacts() with { MethodologyPath = null };

        var dataset = Builder.Build(CreateMetadata(), facts)[1];

        Assert.False(dataset.ContainsKey("measurementTechnique"));
    }

    [Fact]
    public void The_web_page_points_to_the_dataset_as_its_main_entity()
    {
        var webPage = Builder.Build(CreateMetadata(), CreateFacts())[0];

        Assert.Equal("WebPage", (string?)webPage["@type"]);
        Assert.Equal("https://virtualeconomyindex.com/indexes/cs2-100/#dataset", (string?)webPage["mainEntity"]!["@id"]);
    }
}
