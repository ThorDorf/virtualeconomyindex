using System.Text.Json.Nodes;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Organization;

public interface IOrganizationNodeBuilder
{
    /// <summary>The site-wide <c>Organization</c> node and <c>WebSite</c> node, for the home page only.</summary>
    IReadOnlyList<JsonObject> Build();
}
