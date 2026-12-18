using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.StructuredData.Organization;
using VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Organization;

public sealed class OrganizationNodeBuilderTests
{
    private const string SocialProfileUrl = "https://social.example.test/virtual-economy-index";

    private static OrganizationNodeBuilder CreateBuilder(OrganizationOptions options)
    {
        return new OrganizationNodeBuilder(
            StructuredDataTestSupport.CreateIdentifiers(),
            new AbsoluteUrlBuilder(Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" })),
            Options.Create(options));
    }

    [Fact]
    public void The_nodes_equal_the_site_wide_example_of_the_playbook_when_one_social_profile_is_configured()
    {
        var options = new OrganizationOptions();
        options.SocialProfileUrls.Add(SocialProfileUrl);

        var nodes = CreateBuilder(options).Build();

        var expected = JsonNode.Parse("""
            [
              {
                "@type": "Organization",
                "@id": "https://virtualeconomyindex.com/#organization",
                "name": "Virtual Economy Index",
                "url": "https://virtualeconomyindex.com/",
                "logo": "https://virtualeconomyindex.com/images/logo-512.png",
                "description": "Neutral index of virtual economies: prices, price history, marketplace comparison and named indexes for virtual items and game currencies.",
                "sameAs": ["https://social.example.test/virtual-economy-index"],
                "contactPoint": {
                  "@type": "ContactPoint",
                  "contactType": "press",
                  "url": "https://virtualeconomyindex.com/press/"
                }
              },
              {
                "@type": "WebSite",
                "@id": "https://virtualeconomyindex.com/#website",
                "name": "Virtual Economy Index",
                "alternateName": "VEI",
                "url": "https://virtualeconomyindex.com/",
                "publisher": { "@id": "https://virtualeconomyindex.com/#organization" }
              }
            ]
            """);
        var actual = System.Text.Json.JsonSerializer.SerializeToNode(nodes);
        Assert.True(JsonNode.DeepEquals(expected, actual), JsonSerializeAll(nodes));
    }

    [Fact]
    public void Both_nodes_carry_the_identifiers_shared_by_the_site()
    {
        var nodes = CreateBuilder(new OrganizationOptions()).Build();

        Assert.Equal("https://virtualeconomyindex.com/#organization", (string?)nodes[0]["@id"]);
        Assert.Equal("https://virtualeconomyindex.com/#website", (string?)nodes[1]["@id"]);
    }

    [Fact]
    public void The_same_sameAs_property_is_absent_when_no_social_profile_is_configured()
    {
        var nodes = CreateBuilder(new OrganizationOptions()).Build();

        Assert.DoesNotContain("sameAs", nodes[0]!.AsObject().Select(property => property.Key));
    }

    [Fact]
    public void No_potentialAction_appears_anywhere_in_the_nodes()
    {
        var options = new OrganizationOptions();
        options.SocialProfileUrls.Add(SocialProfileUrl);

        var nodes = CreateBuilder(options).Build();

        Assert.DoesNotContain("potentialAction", JsonSerializeAll(nodes), StringComparison.Ordinal);
    }

    private static string JsonSerializeAll(IEnumerable<JsonObject> nodes) =>
        string.Join("\n", nodes.Select(node => node.ToJsonString()));
}
