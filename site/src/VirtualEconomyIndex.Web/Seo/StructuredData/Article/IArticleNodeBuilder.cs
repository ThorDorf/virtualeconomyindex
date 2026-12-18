using System.Text.Json.Nodes;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Article;

public interface IArticleNodeBuilder
{
    /// <summary>Builds the <c>Article</c> node of a long-form page.</summary>
    JsonObject Build(ArticleFacts facts);
}
