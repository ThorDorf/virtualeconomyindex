using VirtualEconomyIndex.Web.Features.Content.FrontMatter;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.FrontMatter;

public sealed class ContentFrontMatterValidatorTests
{
    private static readonly ContentFrontMatterValidator Validator = ContentFrontMatterFixtures.CreateValidator();

    public static TheoryData<string> TemplateNames =>
        ["article", "author", "glossary", "guide", "legal", "marketplace", "methodology", "page", "statistics", "tool", "update"];

    [Theory]
    [MemberData(nameof(TemplateNames))]
    public void Each_filled_template_is_valid(string templateName)
    {
        var errors = Validator.Validate(ContentFrontMatterFixtures.ParseFilledTemplate(templateName));

        Assert.Empty(errors);
    }

    [Fact]
    public void A_published_article_with_every_required_field_is_valid()
    {
        var file = Published(ContentFrontMatterFixtures.ParseFilledTemplate("article"));

        Assert.Empty(Validator.Validate(file));
    }

    [Fact]
    public void An_unfilled_template_description_is_rejected()
    {
        var file = ContentFrontMatterFixtures.Parser.Parse(ContentFrontMatterFixtures.ReadTemplate("article"));

        AssertSingle(file, ContentValidationRule.DescriptionLength, "description");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("A title that is far too long for the sixty character limit of a title")]
    public void A_title_that_is_empty_or_too_long_is_rejected(string title)
    {
        AssertSingle(Article(frontMatter => frontMatter with { Title = title }), ContentValidationRule.TitleLength, "title");
    }

    [Fact]
    public void A_title_of_exactly_sixty_characters_is_accepted()
    {
        Assert.Empty(Validator.Validate(Article(frontMatter => frontMatter with { Title = new string('a', 60) })));
    }

    [Theory]
    [InlineData(119)]
    [InlineData(156)]
    [InlineData(0)]
    public void A_description_outside_120_to_155_characters_is_rejected(int length)
    {
        AssertSingle(Article(frontMatter => frontMatter with { Description = new string('a', length) }), ContentValidationRule.DescriptionLength, "description");
    }

    [Theory]
    [InlineData(120)]
    [InlineData(155)]
    public void A_description_at_the_limits_is_accepted(int length)
    {
        Assert.Empty(Validator.Validate(Article(frontMatter => frontMatter with { Description = new string('a', length) })));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Upper-Case")]
    [InlineData("double--hyphen")]
    [InlineData("-leading")]
    [InlineData("trailing-")]
    [InlineData("with space")]
    [InlineData("under_score")]
    public void A_malformed_slug_is_rejected(string slug)
    {
        AssertSingle(Article(frontMatter => frontMatter with { Slug = slug }), ContentValidationRule.SlugFormat, "slug");
    }

    [Theory]
    [InlineData("article")]
    [InlineData("guide")]
    [InlineData("update")]
    public void Takeaways_must_be_exactly_three_for_article_guide_and_update(string templateName)
    {
        foreach (var count in new[] { 0, 2, 4 })
        {
            var file = ContentFrontMatterFixtures.ParseFilledTemplate(templateName);
            file = file with { FrontMatter = file.FrontMatter with { Takeaways = Enumerable.Repeat("Takeaway.", count).ToList() } };

            AssertSingle(file, ContentValidationRule.TakeawayCount, "takeaways");
        }
    }

    [Theory]
    [InlineData("article")]
    [InlineData("guide")]
    [InlineData("update")]
    [InlineData("statistics")]
    public void At_least_two_sources_are_needed_for_article_guide_update_and_statistics(string templateName)
    {
        var file = ContentFrontMatterFixtures.ParseFilledTemplate(templateName);
        file = file with { FrontMatter = file.FrontMatter with { Sources = [file.FrontMatter.Sources[0]] } };

        AssertSingle(file, ContentValidationRule.SourceCount, "sources");
    }

    [Fact]
    public void Takeaways_and_sources_are_not_required_for_other_types()
    {
        Assert.Empty(Validator.Validate(ContentFrontMatterFixtures.ParseFilledTemplate("page")));
        Assert.Empty(Validator.Validate(ContentFrontMatterFixtures.ParseFilledTemplate("marketplace")));
    }

    [Theory]
    [InlineData("article")]
    [InlineData("marketplace")]
    [InlineData("legal")]
    public void A_missing_author_is_rejected(string templateName)
    {
        var file = ContentFrontMatterFixtures.ParseFilledTemplate(templateName);
        file = file with { FrontMatter = file.FrontMatter with { Author = null } };

        AssertSingle(file, ContentValidationRule.AuthorMissing, "author");
    }

    [Fact]
    public void A_glossary_term_may_have_no_author()
    {
        var file = ContentFrontMatterFixtures.ParseFilledTemplate("glossary");
        file = file with { FrontMatter = file.FrontMatter with { Author = null } };

        Assert.Empty(Validator.Validate(file));
    }

    [Fact]
    public void A_machine_assisted_text_reviewed_by_its_author_is_rejected()
    {
        var file = Article(frontMatter => frontMatter with { MachineAssisted = true, Author = "editorial-team", Reviewer = "editorial-team" });

        AssertSingle(file, ContentValidationRule.ReviewerSameAsAuthor, "reviewer");
    }

    [Fact]
    public void The_same_reviewer_is_accepted_when_the_text_is_not_machine_assisted()
    {
        var file = Article(frontMatter => frontMatter with { MachineAssisted = false, Author = "thor", Reviewer = "thor" });

        Assert.Empty(Validator.Validate(file));
    }

    [Theory]
    [InlineData("reviewer")]
    [InlineData("reviewed")]
    [InlineData("published")]
    public void A_published_file_needs_reviewer_reviewed_and_published(string missingKey)
    {
        var file = Published(ContentFrontMatterFixtures.ParseFilledTemplate("article"));
        file = file with
        {
            FrontMatter = missingKey switch
            {
                "reviewer" => file.FrontMatter with { Reviewer = null },
                "reviewed" => file.FrontMatter with { Reviewed = null },
                _ => file.FrontMatter with { Published = null },
            },
        };

        AssertSingle(file, ContentValidationRule.PublishedFieldMissing, missingKey);
    }

    [Fact]
    public void A_draft_needs_no_reviewer_reviewed_or_published()
    {
        var file = Article(frontMatter => frontMatter with { Reviewer = null, Reviewed = null, Published = null });

        Assert.Empty(Validator.Validate(file));
    }

    [Theory]
    [InlineData("term")]
    [InlineData("short-definition")]
    public void A_glossary_file_needs_a_term_and_a_short_definition(string missingKey)
    {
        var file = ContentFrontMatterFixtures.ParseFilledTemplate("glossary");
        file = file with
        {
            FrontMatter = missingKey == "term"
                ? file.FrontMatter with { Term = null }
                : file.FrontMatter with { ShortDefinition = " " },
        };

        AssertSingle(file, ContentValidationRule.GlossaryTermMissing, missingKey);
    }

    [Fact]
    public void A_short_definition_of_more_than_fifty_words_is_rejected()
    {
        var file = ContentFrontMatterFixtures.ParseFilledTemplate("glossary");
        var fiftyOneWords = string.Join(' ', Enumerable.Repeat("word", 51));
        var fiftyWords = string.Join(' ', Enumerable.Repeat("word", 50));

        AssertSingle(file with { FrontMatter = file.FrontMatter with { ShortDefinition = fiftyOneWords } }, ContentValidationRule.ShortDefinitionTooLong, "short-definition");
        Assert.Empty(Validator.Validate(file with { FrontMatter = file.FrontMatter with { ShortDefinition = fiftyWords } }));
    }

    [Fact]
    public void A_marketplace_file_needs_a_marketplace()
    {
        var file = ContentFrontMatterFixtures.ParseFilledTemplate("marketplace");

        AssertSingle(file with { FrontMatter = file.FrontMatter with { Marketplace = null } }, ContentValidationRule.MarketplaceMissing, "marketplace");
    }

    [Fact]
    public void A_methodology_file_needs_a_metric()
    {
        var file = ContentFrontMatterFixtures.ParseFilledTemplate("methodology");

        AssertSingle(file with { FrontMatter = file.FrontMatter with { Metric = null } }, ContentValidationRule.MetricMissing, "metric");
    }

    [Fact]
    public void A_body_line_that_starts_a_level_one_heading_is_rejected()
    {
        var file = Article(body: "Lead.\n\n# Another title\n\n## Fine\n");

        var error = Assert.Single(Validator.Validate(file));
        Assert.Equal(ContentValidationRule.BodyHeadingLevelOne, error.Rule);
        Assert.Contains("line 3", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Level_two_headings_and_hash_signs_without_a_space_are_accepted()
    {
        Assert.Empty(Validator.Validate(Article(body: "## Fine\n\n#hashtag\n\ntext # inside\n")));
    }

    [Fact]
    public void An_owner_placeholder_in_a_published_file_is_rejected_and_in_a_draft_is_not()
    {
        var body = "The figure is [[OWNER: fill in the figure]].\n";

        AssertSingle(Published(Article(body: body)), ContentValidationRule.OwnerPlaceholderPublished, "body");
        Assert.Empty(Validator.Validate(Article(body: body)));
    }

    [Fact]
    public void An_owner_placeholder_in_the_front_matter_of_a_published_file_is_rejected()
    {
        var file = Published(Article(frontMatter => frontMatter with { Takeaways = ["One.", "[[OWNER: two]]", "Three."] }));

        AssertSingle(file, ContentValidationRule.OwnerPlaceholderPublished, "body");
    }

    [Fact]
    public void Every_broken_rule_gives_its_own_error()
    {
        var file = Article(frontMatter => frontMatter with { Title = string.Empty, Slug = "Bad Slug", Takeaways = [] }, body: "# Title\n");

        var rules = Validator.Validate(file).Select(error => error.Rule).ToHashSet();

        Assert.Equal(
            [ContentValidationRule.TitleLength, ContentValidationRule.SlugFormat, ContentValidationRule.TakeawayCount, ContentValidationRule.BodyHeadingLevelOne],
            rules.Order());
    }

    [Fact]
    public void The_limits_come_from_the_options()
    {
        var validator = ContentFrontMatterFixtures.CreateValidator(new ContentFrontMatterOptions { TitleMaximumLength = 10 });

        var errors = validator.Validate(ContentFrontMatterFixtures.ParseFilledTemplate("article"));

        Assert.Equal(ContentValidationRule.TitleLength, Assert.Single(errors).Rule);
    }

    private static ContentFile Article(Func<ContentFrontMatter, ContentFrontMatter>? change = null, string? body = null)
    {
        var file = ContentFrontMatterFixtures.ParseFilledTemplate("article");
        return new ContentFile(change is null ? file.FrontMatter : change(file.FrontMatter), body ?? file.BodyMarkdown);
    }

    private static ContentFile Published(ContentFile file) =>
        file with
        {
            FrontMatter = file.FrontMatter with
            {
                Status = ContentStatus.Published,
                Reviewer = "reviewer-slug",
                Reviewed = new DateOnly(2026, 1, 2),
                Published = new DateOnly(2026, 1, 1),
            },
        };

    private static void AssertSingle(ContentFile file, ContentValidationRule rule, string key)
    {
        var error = Assert.Single(Validator.Validate(file));
        Assert.Equal(rule, error.Rule);
        Assert.Equal(key, error.Key);
    }
}
