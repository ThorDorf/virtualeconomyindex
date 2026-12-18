using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Article;

public sealed class ArticleNodeBuilder(
    StructuredDataIdentifiers identifiers,
    IAbsoluteUrlBuilder absoluteUrlBuilder,
    IOptions<SeoOptions> seoOptions) : IArticleNodeBuilder
{
    public JsonObject Build(ArticleFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var pageUrl = identifiers.ForPage(facts.Path);
        var images = new JsonArray();
        var imagePaths = facts.ImagePaths.Count > 0
            ? facts.ImagePaths
            : [seoOptions.Value.DefaultSocialImagePath];
        foreach (var imagePath in imagePaths)
        {
            images.Add(absoluteUrlBuilder.Build(imagePath));
        }

        // dateModified is never earlier than datePublished.
        var modifiedAtUtc = facts.ModifiedAtUtc > facts.PublishedAtUtc ? facts.ModifiedAtUtc : facts.PublishedAtUtc;

        var node = new JsonObject
        {
            ["@type"] = "Article",
            ["@id"] = identifiers.ForFragment(facts.Path, "article"),
            ["mainEntityOfPage"] = pageUrl,
            ["headline"] = facts.Headline,
            ["description"] = facts.Description,
            ["image"] = images,
            ["datePublished"] = JsonLdFormats.Instant(facts.PublishedAtUtc),
            ["dateModified"] = JsonLdFormats.Instant(modifiedAtUtc),
            ["publisher"] = new JsonObject { ["@id"] = identifiers.Organization },
        };

        node["author"] = facts.AuthorName is null
            ? new JsonObject { ["@id"] = identifiers.Organization }
            : BuildPerson(facts.AuthorName, facts.AuthorPath);

        return node;
    }

    private JsonObject BuildPerson(string authorName, string? authorPath)
    {
        var person = new JsonObject
        {
            ["@type"] = "Person",
            ["name"] = authorName,
        };

        if (authorPath is not null)
        {
            person["url"] = absoluteUrlBuilder.Build(authorPath);
        }

        return person;
    }
}
