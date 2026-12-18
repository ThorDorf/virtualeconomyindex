using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Organization;

public sealed class OrganizationNodeBuilder(
    StructuredDataIdentifiers identifiers,
    IAbsoluteUrlBuilder absoluteUrlBuilder,
    IOptions<OrganizationOptions> options) : IOrganizationNodeBuilder
{
    public IReadOnlyList<JsonObject> Build()
    {
        var settings = options.Value;

        var organization = new JsonObject
        {
            ["@type"] = "Organization",
            ["@id"] = identifiers.Organization,
            ["name"] = settings.Name,
            ["url"] = identifiers.ForPage("/"),
            ["logo"] = absoluteUrlBuilder.Build(settings.LogoPath),
            ["description"] = settings.Description,
        };

        if (settings.SocialProfileUrls.Count > 0)
        {
            var sameAs = new JsonArray();
            foreach (var profileUrl in settings.SocialProfileUrls)
            {
                sameAs.Add(profileUrl);
            }

            organization["sameAs"] = sameAs;
        }

        organization["contactPoint"] = new JsonObject
        {
            ["@type"] = "ContactPoint",
            ["contactType"] = "press",
            ["url"] = absoluteUrlBuilder.Build(settings.PressPath),
        };

        var website = new JsonObject
        {
            ["@type"] = "WebSite",
            ["@id"] = identifiers.Website,
            ["name"] = settings.Name,
            ["alternateName"] = settings.AlternateName,
            ["url"] = identifiers.ForPage("/"),
            ["publisher"] = new JsonObject { ["@id"] = identifiers.Organization },
        };

        return [organization, website];
    }
}
