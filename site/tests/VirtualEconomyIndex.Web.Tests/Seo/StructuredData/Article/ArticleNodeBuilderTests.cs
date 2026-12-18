using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.StructuredData.Article;
using VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Article;

public sealed class ArticleNodeBuilderTests
{
    private const string ArticlePath = "/learn/how-steam-market-fees-work/";

    private static ArticleNodeBuilder CreateBuilder() => new(
        StructuredDataTestSupport.CreateIdentifiers(),
        new AbsoluteUrlBuilder(Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" })),
        Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" }));

    private static ArticleFacts CreateFacts(
        IReadOnlyList<string>? imagePaths = null,
        string? authorName = "Test Author",
        string? authorPath = "/authors/test-author/",
        DateTime? modifiedAtUtc = null) => new(
        Headline: "How Steam Community Market fees work",
        Description: "What the Steam Community Market deducts from a sale, with worked examples.",
        Path: ArticlePath,
        ImagePaths: imagePaths ?? ["/images/learn/how-steam-market-fees-work.webp"],
        PublishedAtUtc: new DateTime(2027, 1, 20, 9, 0, 0, DateTimeKind.Utc),
        ModifiedAtUtc: modifiedAtUtc ?? new DateTime(2027, 2, 11, 14, 30, 0, DateTimeKind.Utc),
        AuthorName: authorName,
        AuthorPath: authorPath);

    [Fact]
    public void The_node_equals_the_article_example_of_the_playbook()
    {
        var node = CreateBuilder().Build(CreateFacts());

        var expected = JsonNode.Parse("""
            {
              "@type": "Article",
              "@id": "https://virtualeconomyindex.com/learn/how-steam-market-fees-work/#article",
              "mainEntityOfPage": "https://virtualeconomyindex.com/learn/how-steam-market-fees-work/",
              "headline": "How Steam Community Market fees work",
              "description": "What the Steam Community Market deducts from a sale, with worked examples.",
              "image": ["https://virtualeconomyindex.com/images/learn/how-steam-market-fees-work.webp"],
              "datePublished": "2027-01-20T09:00:00Z",
              "dateModified": "2027-02-11T14:30:00Z",
              "author": {
                "@type": "Person",
                "name": "Test Author",
                "url": "https://virtualeconomyindex.com/authors/test-author/"
              },
              "publisher": { "@id": "https://virtualeconomyindex.com/#organization" }
            }
            """);
        Assert.True(JsonNode.DeepEquals(expected, node), node.ToJsonString());
    }

    [Fact]
    public void The_type_is_Article_and_never_NewsArticle()
    {
        var node = CreateBuilder().Build(CreateFacts());

        Assert.Equal("Article", node["@type"]?.GetValue<string>());
    }

    [Fact]
    public void Without_an_author_the_organization_is_the_author()
    {
        var node = CreateBuilder().Build(CreateFacts(authorName: null, authorPath: null));

        var author = node["author"]?.AsObject();
        Assert.NotNull(author);
        Assert.Single(author);
        Assert.Equal("https://virtualeconomyindex.com/#organization", author["@id"]?.GetValue<string>());
    }

    [Fact]
    public void Without_images_the_default_social_image_is_used()
    {
        var node = CreateBuilder().Build(CreateFacts(imagePaths: []));

        var images = node["image"]?.AsArray();
        Assert.NotNull(images);
        Assert.Single(images);
        Assert.Equal("https://virtualeconomyindex.com/images/social-default.png", images[0]?.GetValue<string>());
    }

    [Fact]
    public void Every_image_path_becomes_an_absolute_url_in_order()
    {
        var node = CreateBuilder().Build(CreateFacts(imagePaths: ["/images/a.webp", "/images/b.webp"]));

        var images = node["image"]!.AsArray().Select(image => image!.GetValue<string>()).ToArray();
        Assert.Equal(
            ["https://virtualeconomyindex.com/images/a.webp", "https://virtualeconomyindex.com/images/b.webp"],
            images);
    }

    [Fact]
    public void Date_modified_is_never_earlier_than_date_published()
    {
        var node = CreateBuilder().Build(CreateFacts(modifiedAtUtc: new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc)));

        Assert.Equal("2027-01-20T09:00:00Z", node["datePublished"]?.GetValue<string>());
        Assert.Equal("2027-01-20T09:00:00Z", node["dateModified"]?.GetValue<string>());
    }
}
