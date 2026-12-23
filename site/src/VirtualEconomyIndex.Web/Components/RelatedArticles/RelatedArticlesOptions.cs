namespace VirtualEconomyIndex.Web.Components.RelatedArticles;

/// <summary>The <c>RelatedArticles</c> configuration section.</summary>
public sealed class RelatedArticlesOptions
{
    public const string SectionName = "RelatedArticles";

    /// <summary>The slugs of the articles about a page, by the path of the page. A draft is left out until it is published.</summary>
    public Dictionary<string, IList<string>> Pages { get; } = new(StringComparer.Ordinal);
}
