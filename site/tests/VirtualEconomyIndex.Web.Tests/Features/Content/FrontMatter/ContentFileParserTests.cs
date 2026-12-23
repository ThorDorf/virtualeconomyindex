using VirtualEconomyIndex.Web.Features.Content.FrontMatter;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.FrontMatter;

public sealed class ContentFileParserTests
{
    public static TheoryData<string, ContentFileType> TemplateTypes => new()
    {
        { "article", ContentFileType.Article },
        { "author", ContentFileType.Author },
        { "glossary", ContentFileType.Glossary },
        { "guide", ContentFileType.Guide },
        { "legal", ContentFileType.Legal },
        { "marketplace", ContentFileType.Marketplace },
        { "methodology", ContentFileType.Methodology },
        { "page", ContentFileType.Page },
        { "statistics", ContentFileType.Statistics },
        { "tool", ContentFileType.Tool },
        { "update", ContentFileType.Update },
    };

    [Theory]
    [MemberData(nameof(TemplateTypes))]
    public void Every_template_parses_unchanged(string templateName, ContentFileType expectedType)
    {
        var file = ContentFrontMatterFixtures.Parser.Parse(ContentFrontMatterFixtures.ReadTemplate(templateName));

        Assert.Equal(expectedType, file.FrontMatter.Type);
        Assert.Equal(ContentStatus.Draft, file.FrontMatter.Status);
        Assert.Equal("slug-of-this-page", file.FrontMatter.Slug);
        Assert.Equal(new DateOnly(2026, 1, 1), file.FrontMatter.Published);
        Assert.Null(file.FrontMatter.Reviewer);
        Assert.Null(file.FrontMatter.Reviewed);
        Assert.StartsWith("\n", file.BodyMarkdown[..1], StringComparison.Ordinal);
        Assert.DoesNotContain("---\ntitle", file.BodyMarkdown, StringComparison.Ordinal);
    }

    [Fact]
    public void A_game_slug_with_a_hyphen_is_read()
    {
        var text = ContentFrontMatterFixtures.ReadTemplate("article").Replace("game: cs2", "game: hypixel-skyblock", StringComparison.Ordinal);

        Assert.Equal(ContentGame.HypixelSkyblock, ContentFrontMatterFixtures.Parser.Parse(text).FrontMatter.Game);
    }

    [Fact]
    public void The_article_template_is_read_into_typed_values()
    {
        var frontMatter = ContentFrontMatterFixtures.Parser.Parse(ContentFrontMatterFixtures.ReadTemplate("article")).FrontMatter;

        Assert.Equal(ContentGame.Cs2, frontMatter.Game);
        Assert.Equal("editorial-team", frontMatter.Author);
        Assert.True(frontMatter.MachineAssisted);
        Assert.Equal(3, frontMatter.Takeaways.Count);
        Assert.Equal(["First takeaway.", "Second takeaway.", "Third takeaway."], frontMatter.Takeaways);
        Assert.Equal(2, frontMatter.Sources.Count);
        Assert.Equal(new ContentSource("Title of the first source", "https://example.com/first"), frontMatter.Sources[0]);
        Assert.Equal(ContentDisclosure.None, frontMatter.Disclosure);
        Assert.Empty(frontMatter.RelatedTools);
        Assert.Null(frontMatter.WorkingTitle);
    }

    [Fact]
    public void The_methodology_changelog_and_glossary_keys_are_read()
    {
        var methodology = ContentFrontMatterFixtures.Parser.Parse(ContentFrontMatterFixtures.ReadTemplate("methodology")).FrontMatter;
        var glossary = ContentFrontMatterFixtures.Parser.Parse(ContentFrontMatterFixtures.ReadTemplate("glossary")).FrontMatter;

        Assert.Equal("metric-key", methodology.Metric);
        Assert.Equal(new ContentChangelogEntry(new DateOnly(2026, 1, 1), "First version."), Assert.Single(methodology.Changelog));
        Assert.Equal("Term", glossary.Term);
        Assert.Equal("Definition of at most 50 words.", glossary.ShortDefinition);
    }

    [Fact]
    public void The_body_is_everything_after_the_second_delimiter_even_when_it_contains_a_rule()
    {
        var file = ContentFrontMatterFixtures.Parser.Parse(
            ContentFrontMatterFixtures.Document("type: page\nstatus: draft", "First.\n\n---\n\nSecond.\n"));

        Assert.Equal("First.\n\n---\n\nSecond.\n", file.BodyMarkdown);
    }

    [Fact]
    public void Windows_line_endings_and_a_byte_order_mark_are_accepted()
    {
        var text = "\uFEFF---\r\ntype: page\r\nstatus: published\r\ntitle: Hello\r\n---\r\nBody\r\n";

        var file = ContentFrontMatterFixtures.Parser.Parse(text);

        Assert.Equal(ContentStatus.Published, file.FrontMatter.Status);
        Assert.Equal("Hello", file.FrontMatter.Title);
        Assert.Equal("Body\r\n", file.BodyMarkdown);
    }

    [Theory]
    [InlineData("")]
    [InlineData("No front matter at all.\n")]
    [InlineData("---\ntype: page\nstatus: draft\n")]
    [InlineData("Text first\n---\ntype: page\nstatus: draft\n---\nBody")]
    [InlineData("--- \ntype: page\nstatus: draft\n---\nBody")]
    [InlineData("---\n---\nBody")]
    public void A_missing_or_malformed_block_throws(string text)
    {
        Assert.Throws<ContentFormatException>(() => ContentFrontMatterFixtures.Parser.Parse(text));
    }

    [Fact]
    public void An_unknown_key_throws_and_names_the_key()
    {
        var exception = Assert.Throws<ContentFormatException>(() =>
            ContentFrontMatterFixtures.Parser.Parse(ContentFrontMatterFixtures.Document("type: page\nstatus: draft\nrelated_tools: []")));

        Assert.Equal("related_tools", exception.Key);
        Assert.Contains("related_tools", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("type: recipe\nstatus: draft", "type")]
    [InlineData("type: page\nstatus: archived", "status")]
    [InlineData("type: page\nstatus: draft\ngame: chess", "game")]
    [InlineData("type: page\nstatus: draft\ndisclosure: sometimes", "disclosure")]
    public void An_unknown_enumeration_value_throws_and_names_the_key(string lines, string expectedKey)
    {
        var exception = Assert.Throws<ContentFormatException>(() =>
            ContentFrontMatterFixtures.Parser.Parse(ContentFrontMatterFixtures.Document(lines)));

        Assert.Equal(expectedKey, exception.Key);
    }

    [Theory]
    [InlineData("status: draft", "type")]
    [InlineData("type: page", "status")]
    public void A_missing_type_or_status_throws(string lines, string expectedKey)
    {
        var exception = Assert.Throws<ContentFormatException>(() =>
            ContentFrontMatterFixtures.Parser.Parse(ContentFrontMatterFixtures.Document(lines)));

        Assert.Equal(expectedKey, exception.Key);
    }

    [Theory]
    [InlineData("published: 01/02/2026", "published")]
    [InlineData("machine-assisted: maybe", "machine-assisted")]
    [InlineData("takeaways: one", "takeaways")]
    [InlineData("sources:\n  - title: A", "sources.url")]
    [InlineData("sources:\n  - title: A\n    url: B\n    note: C", "sources.note")]
    [InlineData("changelog:\n  - date: soon\n    change: X", "changelog.date")]
    [InlineData("title:\n  - a", "title")]
    public void A_wrong_value_shape_throws_and_names_the_key(string extraLines, string expectedKey)
    {
        var exception = Assert.Throws<ContentFormatException>(() =>
            ContentFrontMatterFixtures.Parser.Parse(ContentFrontMatterFixtures.Document("type: page\nstatus: draft\n" + extraLines)));

        Assert.Equal(expectedKey, exception.Key);
    }

    [Fact]
    public void Invalid_yaml_throws()
    {
        Assert.Throws<ContentFormatException>(() =>
            ContentFrontMatterFixtures.Parser.Parse(ContentFrontMatterFixtures.Document("type: page\nstatus: [draft")));
    }

    [Fact]
    public void A_duplicate_key_throws()
    {
        Assert.Throws<ContentFormatException>(() =>
            ContentFrontMatterFixtures.Parser.Parse(ContentFrontMatterFixtures.Document("type: page\nstatus: draft\nstatus: published")));
    }
}
