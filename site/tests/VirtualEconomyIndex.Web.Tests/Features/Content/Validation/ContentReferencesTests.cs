namespace VirtualEconomyIndex.Web.Tests.Features.Content.Validation;

/// <summary>
/// The references between content files, checked for <c>status: published</c> files (see
/// <see cref="ContentReferenceChecker"/>). <c>related-items</c> slugs live in the database and are not checked here.
/// </summary>
public sealed class ContentReferencesTests
{
    private const string ValidFixtureRelatedLines = "related-terms: [term-one]\nrelated-tools: [tool-one]";

    [Fact]
    public void The_published_files_of_the_repository_have_no_broken_references()
    {
        var problems = ContentReferenceChecker.FindProblems(ContentLibrary.Repository, ShortCodeConfigurationReader.ReadRepositoryKnownNames());

        Assert.Empty(problems);
    }

    [Fact]
    public void A_published_fixture_with_an_unknown_related_term_fails_on_a_copy_of_the_content_folder()
    {
        using var folder = new TemporaryContentFolder();
        folder.CopyFrom(ContentFolderLocator.ContentDirectory);
        folder.AddFile("articles/broken-reference-fixture.md", ContentFixtures.PublishedArticle("broken-reference-fixture", "related-terms: [no-such-term]", "Text."));

        var problems = ProblemsIn(folder);

        Assert.Contains(problems, problem => problem.Contains("related-terms names 'no-such-term'", StringComparison.Ordinal));
    }

    [Fact]
    public void A_draft_fixture_with_an_unknown_related_term_is_not_checked()
    {
        using var folder = new TemporaryContentFolder();
        folder.AddFile("articles/draft-fixture.md", ContentFixtures.PublishedArticle("draft-fixture", "related-terms: [no-such-term]", "Text.").Replace("status: published", "status: draft", StringComparison.Ordinal));

        Assert.Empty(ProblemsIn(folder));
    }

    [Fact]
    public void Related_items_are_not_checked_against_files()
    {
        using var folder = new TemporaryContentFolder();
        folder.AddFile("articles/item-fixture.md", ContentFixtures.PublishedArticle("item-fixture", "related-items: [no-such-item]", "Text."));

        Assert.Empty(ProblemsIn(folder));
    }

    [Fact]
    public void A_valid_published_fixture_with_existing_references_has_no_problems()
    {
        using var folder = new TemporaryContentFolder();
        folder.AddFile("glossary/term-one.md", ContentFixtures.PublishedGlossaryTerm("term-one"));
        folder.AddFile("tools/tool-one.md", "---\ntitle: Tool one\nslug: tool-one\ntype: tool\nstatus: published\ngame: cs2\n---\nText.\n");
        folder.AddFile("authors/founder.md", ContentFixtures.Author("founder"));
        folder.AddFile("articles/valid-fixture.md", ContentFixtures.PublishedArticle("valid-fixture", ValidFixtureRelatedLines, "Text with a [link](/cs2/cases/) and {{price:ak-47-redline}}."));

        Assert.Empty(ProblemsIn(folder));
    }

    [Theory]
    [InlineData("Text with {{price-typo:ak-47-redline}}.", "price-typo")]
    [InlineData("A [relative link](about.md) in the text.", "about.md")]
    [InlineData("A [link without slash](/cs2/cases).", "/cs2/cases")]
    [InlineData("A ![](/images/objects/no-such-drawing-256.webp) picture.", "no-such-drawing")]
    public void A_broken_body_is_reported(string body, string expectedProblemFragment)
    {
        using var folder = new TemporaryContentFolder();
        folder.AddFile("articles/body-fixture.md", ContentFixtures.PublishedArticle("body-fixture", string.Empty, body));

        var problems = ProblemsIn(folder);

        Assert.Contains(problems, problem => problem.Contains(expectedProblemFragment, StringComparison.Ordinal));
    }

    [Fact]
    public void Known_short_codes_of_every_kind_are_not_reported()
    {
        using var folder = new TemporaryContentFolder();
        folder.AddFile("articles/known-codes.md", ContentFixtures.PublishedArticle("known-codes", string.Empty, "{{as-of}} {{count:cases}} {{fee:x:seller}} {{chart:item:ak-47-redline:90-days}}"));

        Assert.Empty(ProblemsIn(folder));
    }

    [Theory]
    [InlineData("A [home](/) link and a [section](/cs2/cases/#top) link.")]
    [InlineData("An [external page](https://example.com/page) and a [mail](mailto:someone@example.com) link.")]
    [InlineData("A [fragment](#table-of-contents) link.")]
    [InlineData("A [protocol relative](//example.com/page) link.")]
    [InlineData("A [![](/images/objects/coin-gold-256.webp)link with a picture](/cs2/cases/).")]
    public void Valid_and_external_links_are_not_reported(string body)
    {
        using var folder = new TemporaryContentFolder();
        folder.AddFile("articles/link-fixture.md", ContentFixtures.PublishedArticle("link-fixture", string.Empty, body));

        Assert.Empty(ProblemsIn(folder));
    }

    [Fact]
    public void Two_files_with_the_same_slug_in_one_folder_are_reported()
    {
        using var folder = new TemporaryContentFolder();
        folder.AddFile("articles/first.md", ContentFixtures.PublishedArticle("same-slug", string.Empty, "Text."));
        folder.AddFile("articles/second.md", ContentFixtures.PublishedArticle("same-slug", string.Empty, "Text."));

        var problems = ProblemsIn(folder);

        Assert.Contains(problems, problem => problem.Contains("slugs are unique inside a folder", StringComparison.Ordinal));
    }

    private static IReadOnlyList<string> ProblemsIn(TemporaryContentFolder folder) =>
        ContentReferenceChecker.FindProblems(ContentLibrary.Load(folder.FolderPath), ShortCodeConfigurationReader.ReadRepositoryKnownNames());
}
