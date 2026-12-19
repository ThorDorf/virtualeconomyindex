using System.Text.Json.Nodes;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.ProfilePage;

public sealed class ProfilePageNodeBuilder(
    IWebPageNodeBuilder webPageNodeBuilder,
    StructuredDataIdentifiers identifiers) : IProfilePageNodeBuilder
{
    private const string PersonFragment = "person";
    private const string ProfilePageType = "ProfilePage";

    public IReadOnlyList<JsonObject> Build(PageMetadata metadata, string name, string? jobTitle, IReadOnlyList<string> sameAsUrls)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(sameAsUrls);

        var personIdentifier = identifiers.ForFragment(metadata.CanonicalPath, PersonFragment);

        var webPage = webPageNodeBuilder.Build(metadata, mainEntityIdentifier: personIdentifier, type: ProfilePageType);

        var person = new JsonObject
        {
            ["@type"] = "Person",
            ["@id"] = personIdentifier,
            ["name"] = name,
            ["url"] = identifiers.ForPage(metadata.CanonicalPath),
        };

        if (jobTitle is not null)
        {
            person["jobTitle"] = jobTitle;
        }

        if (sameAsUrls.Count > 0)
        {
            person["sameAs"] = new JsonArray([.. sameAsUrls.Select(url => (JsonNode)JsonValue.Create(url)!)]);
        }

        return [webPage, person];
    }
}
