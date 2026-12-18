using System.Text.Json.Nodes;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Dataset;

public interface IDatasetNodeBuilder
{
    /// <summary>Builds the <c>WebPage</c> node and the <c>Dataset</c> node of an index or statistics page (playbook 5.4).</summary>
    IReadOnlyList<JsonObject> Build(PageMetadata metadata, DatasetFacts facts);
}
