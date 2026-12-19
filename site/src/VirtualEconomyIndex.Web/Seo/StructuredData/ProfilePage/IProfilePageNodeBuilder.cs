using System.Text.Json.Nodes;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.ProfilePage;

public interface IProfilePageNodeBuilder
{
    /// <summary>
    /// The <c>ProfilePage</c> node of an author page, whose main entity is the <c>Person</c> node, followed by that
    /// <c>Person</c> node.
    /// </summary>
    IReadOnlyList<JsonObject> Build(PageMetadata metadata, string name, string? jobTitle, IReadOnlyList<string> sameAsUrls);
}
