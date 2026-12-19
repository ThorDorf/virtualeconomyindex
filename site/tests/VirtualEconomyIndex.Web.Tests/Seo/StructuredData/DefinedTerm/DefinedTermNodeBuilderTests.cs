using System.Text.Json.Nodes;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;
using VirtualEconomyIndex.Web.Seo.StructuredData.DefinedTerm;
using VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Tests.Seo.StructuredData.DefinedTerm;

public sealed class DefinedTermNodeBuilderTests
{
    private const string TermPath = "/glossary/float-value/";

    private static DefinedTermNodeBuilder CreateBuilder()
    {
        var identifiers = StructuredDataTestSupport.CreateIdentifiers();
        return new DefinedTermNodeBuilder(new WebPageNodeBuilder(identifiers), identifiers);
    }

    private static PageMetadata CreateMetadata() => new()
    {
        Title = "Float value: glossary of Counter-Strike 2 skins",
        Description = "What the float value of a skin means and how it affects price.",
        CanonicalPath = TermPath,
        ContentModifiedAtUtc = new DateTime(2027, 2, 2, 8, 0, 0, DateTimeKind.Utc),
    };

    [Fact]
    public void The_nodes_equal_the_glossary_term_example()
    {
        var nodes = CreateBuilder().Build(
            CreateMetadata(),
            term: "Float value",
            shortDefinition: "The exact wear of a skin, a number from 0.00 (factory new) to 1.00 (battle-scarred).");

        var expected = JsonNode.Parse("""
            [
              {
                "@type": "WebPage",
                "@id": "https://virtualeconomyindex.com/glossary/float-value/",
                "url": "https://virtualeconomyindex.com/glossary/float-value/",
                "name": "Float value: glossary of Counter-Strike 2 skins",
                "dateModified": "2027-02-02T08:00:00Z",
                "isPartOf": { "@id": "https://virtualeconomyindex.com/#website" },
                "mainEntity": { "@id": "https://virtualeconomyindex.com/glossary/float-value/#term" }
              },
              {
                "@type": "DefinedTerm",
                "@id": "https://virtualeconomyindex.com/glossary/float-value/#term",
                "name": "Float value",
                "description": "The exact wear of a skin, a number from 0.00 (factory new) to 1.00 (battle-scarred).",
                "inDefinedTermSet": "https://virtualeconomyindex.com/glossary/"
              }
            ]
            """);
        var actual = new JsonArray([.. nodes.Select(node => JsonNode.Parse(node.ToJsonString()))]);
        Assert.True(JsonNode.DeepEquals(expected, actual), actual.ToJsonString());
    }

    [Fact]
    public void The_web_page_and_the_term_reference_each_other()
    {
        var nodes = CreateBuilder().Build(CreateMetadata(), "Float value", "A short definition.");

        var webPage = nodes[0];
        var definedTerm = nodes[1];
        Assert.Equal("WebPage", webPage["@type"]?.GetValue<string>());
        Assert.Equal("DefinedTerm", definedTerm["@type"]?.GetValue<string>());
        Assert.Equal(definedTerm["@id"]?.GetValue<string>(), webPage["mainEntity"]?["@id"]?.GetValue<string>());
    }

    [Fact]
    public void The_defined_term_set_is_the_absolute_glossary_hub_by_default()
    {
        var nodes = CreateBuilder().Build(CreateMetadata(), "Float value", "A short definition.");

        Assert.Equal("https://virtualeconomyindex.com/glossary/", nodes[1]["inDefinedTermSet"]?.GetValue<string>());
    }

    [Fact]
    public void A_given_glossary_hub_path_is_used_for_the_defined_term_set()
    {
        var nodes = CreateBuilder().Build(CreateMetadata(), "Float value", "A short definition.", glossaryHubPath: "/glossary-en/");

        Assert.Equal("https://virtualeconomyindex.com/glossary-en/", nodes[1]["inDefinedTermSet"]?.GetValue<string>());
    }

    [Fact]
    public void An_empty_term_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => CreateBuilder().Build(CreateMetadata(), " ", "A short definition."));
    }

    [Fact]
    public void An_empty_short_definition_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => CreateBuilder().Build(CreateMetadata(), "Float value", string.Empty));
    }
}
