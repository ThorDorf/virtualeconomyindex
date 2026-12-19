using System.Text.Json.Nodes;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;
using VirtualEconomyIndex.Web.Seo.StructuredData.ProfilePage;
using VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Tests.Seo.StructuredData.ProfilePage;

public sealed class ProfilePageNodeBuilderTests
{
    private const string AuthorPath = "/authors/test-author/";

    private static ProfilePageNodeBuilder CreateBuilder()
    {
        var identifiers = StructuredDataTestSupport.CreateIdentifiers();
        return new ProfilePageNodeBuilder(new WebPageNodeBuilder(identifiers), identifiers);
    }

    private static PageMetadata CreateMetadata() => new()
    {
        Title = "Test Author: author at Virtual Economy Index",
        Description = "Who Test Author is and how the site's data is produced.",
        CanonicalPath = AuthorPath,
        ContentModifiedAtUtc = new DateTime(2027, 2, 2, 8, 0, 0, DateTimeKind.Utc),
    };

    [Fact]
    public void The_nodes_equal_the_author_page_shape_with_every_optional_value()
    {
        var nodes = CreateBuilder().Build(
            CreateMetadata(),
            name: "Test Author",
            jobTitle: "Market analyst",
            sameAsUrls: ["https://example.com/test-author"]);

        var expected = JsonNode.Parse("""
            [
              {
                "@type": "ProfilePage",
                "@id": "https://virtualeconomyindex.com/authors/test-author/",
                "url": "https://virtualeconomyindex.com/authors/test-author/",
                "name": "Test Author: author at Virtual Economy Index",
                "dateModified": "2027-02-02T08:00:00Z",
                "isPartOf": { "@id": "https://virtualeconomyindex.com/#website" },
                "mainEntity": { "@id": "https://virtualeconomyindex.com/authors/test-author/#person" }
              },
              {
                "@type": "Person",
                "@id": "https://virtualeconomyindex.com/authors/test-author/#person",
                "name": "Test Author",
                "url": "https://virtualeconomyindex.com/authors/test-author/",
                "jobTitle": "Market analyst",
                "sameAs": ["https://example.com/test-author"]
              }
            ]
            """);
        var actual = new JsonArray([.. nodes.Select(node => JsonNode.Parse(node.ToJsonString()))]);
        Assert.True(JsonNode.DeepEquals(expected, actual), actual.ToJsonString());
    }

    [Fact]
    public void A_null_job_title_is_omitted()
    {
        var nodes = CreateBuilder().Build(CreateMetadata(), "Test Author", jobTitle: null, sameAsUrls: ["https://example.com/a"]);

        var person = nodes[1];
        Assert.Equal("Person", person["@type"]?.GetValue<string>());
        Assert.False(person.ContainsKey("jobTitle"));
        Assert.Equal("https://example.com/a", person["sameAs"]?[0]?.GetValue<string>());
    }

    [Fact]
    public void An_empty_same_as_list_is_omitted()
    {
        var nodes = CreateBuilder().Build(CreateMetadata(), "Test Author", jobTitle: "Market analyst", sameAsUrls: []);

        var person = nodes[1];
        Assert.False(person.ContainsKey("sameAs"));
        Assert.Equal("Market analyst", person["jobTitle"]?.GetValue<string>());
    }

    [Fact]
    public void The_page_node_is_a_profile_page_and_refers_to_the_person()
    {
        var nodes = CreateBuilder().Build(CreateMetadata(), "Test Author", jobTitle: null, sameAsUrls: []);

        var page = nodes[0];
        var person = nodes[1];
        Assert.Equal("ProfilePage", page["@type"]?.GetValue<string>());
        Assert.Equal("Person", person["@type"]?.GetValue<string>());
        Assert.Equal(person["@id"]?.GetValue<string>(), page["mainEntity"]?["@id"]?.GetValue<string>());
        Assert.Equal(page["url"]?.GetValue<string>(), person["url"]?.GetValue<string>());
    }

    [Fact]
    public void The_person_name_is_required()
    {
        var builder = CreateBuilder();

        Assert.Throws<ArgumentException>(() => builder.Build(CreateMetadata(), " ", jobTitle: null, sameAsUrls: []));
    }
}
