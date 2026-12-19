using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Tests.Features.Content.FrontMatter;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Validation;

/// <summary>
/// Checks every Markdown file of the repository's <c>content/</c> folder against the front matter rules of
/// <c>content/README.md</c> sections 1 and 2 and the validator of <c>WEB-001</c>. A file breaks the build when it has a
/// problem. Working-material files (underscore names, <c>README.md</c>) are not content and are not checked.
/// </summary>
public sealed class ContentFilesTests
{
    /// <summary>Stands in for a file when the content folder is empty, because a theory needs at least one row.</summary>
    private const string NoContentFilesRow = "(no content files)";

    private static readonly ContentFrontMatterValidator Validator = ContentFrontMatterFixtures.CreateValidator();

    public static TheoryData<string> ContentFilePaths()
    {
        var rows = new TheoryData<string>();
        foreach (var document in ContentLibrary.Repository)
        {
            rows.Add(document.RelativePath);
        }

        if (rows.Count == 0)
        {
            rows.Add(NoContentFilesRow);
        }

        return rows;
    }

    [Theory]
    [MemberData(nameof(ContentFilePaths))]
    public void Each_content_file_follows_the_front_matter_rules(string relativePath)
    {
        if (relativePath == NoContentFilesRow)
        {
            return;
        }

        var document = ContentLibrary.Repository.Single(candidate => candidate.RelativePath == relativePath);
        var authorSlugs = ContentLibrary.SlugsIn(ContentLibrary.Repository, "authors");

        Assert.Empty(ContentFileChecker.FindProblems(document, Validator, authorSlugs));
    }

    [Fact]
    public void An_empty_content_folder_has_no_documents_and_no_problems()
    {
        using var folder = new TemporaryContentFolder();

        var documents = ContentLibrary.Load(folder.FolderPath);

        Assert.Empty(documents);
        Assert.Empty(ContentReferenceChecker.FindProblems(documents, ShortCodeConfigurationReader.ReadRepositoryKnownNames()));
    }

    [Fact]
    public void A_missing_content_folder_has_no_documents()
    {
        var missingFolder = Path.Combine(Path.GetTempPath(), "vei-missing-" + Guid.NewGuid().ToString("N"));

        Assert.Empty(ContentLibrary.Load(missingFolder));
    }

    [Fact]
    public void Working_material_is_not_loaded_as_content()
    {
        using var folder = new TemporaryContentFolder();
        folder.AddFile("README.md", "not front matter");
        folder.AddFile("_templates/article.md", "not front matter");
        folder.AddFile("_drafts/article.md", "not front matter");
        folder.AddFile("legal/cookie-register.json", "{}");

        Assert.Empty(ContentLibrary.Load(folder.FolderPath));
    }

    [Fact]
    public void A_file_in_the_wrong_folder_for_its_type_is_reported()
    {
        using var folder = new TemporaryContentFolder();
        folder.AddFile("articles/wrong-place.md", ContentFixtures.PublishedGlossaryTerm("wrong-place"));

        var problems = ProblemsIn(folder);

        Assert.Contains(problems, problem => problem.Contains("does not belong in the folder 'articles'", StringComparison.Ordinal));
    }

    [Fact]
    public void A_file_whose_name_differs_from_its_slug_is_reported()
    {
        using var folder = new TemporaryContentFolder();
        folder.AddFile("glossary/other-name.md", ContentFixtures.PublishedGlossaryTerm("wrong-place"));

        var problems = ProblemsIn(folder);

        Assert.Contains(problems, problem => problem.Contains("the file name must be the slug 'wrong-place'", StringComparison.Ordinal));
    }

    [Fact]
    public void A_file_that_does_not_parse_is_reported_with_its_path()
    {
        using var folder = new TemporaryContentFolder();
        folder.AddFile("glossary/no-front-matter.md", "Just text, no front matter.\n");

        var problems = ProblemsIn(folder);

        Assert.Contains(problems, problem => problem.StartsWith("glossary/no-front-matter.md: the file does not parse.", StringComparison.Ordinal));
    }

    [Fact]
    public void An_author_or_reviewer_without_a_file_in_authors_is_reported()
    {
        using var folder = new TemporaryContentFolder();
        folder.AddFile("authors/founder.md", ContentFixtures.Author("founder"));
        folder.AddFile("glossary/unknown-author.md", ContentFixtures.PublishedGlossaryTerm("unknown-author", author: "nobody-here", reviewer: "founder"));
        folder.AddFile("glossary/unknown-reviewer.md", ContentFixtures.PublishedGlossaryTerm("unknown-reviewer", author: "founder", reviewer: "ghost"));

        var problems = ProblemsIn(folder);

        Assert.Contains(problems, problem => problem.Contains("author 'nobody-here' has no file in content/authors/", StringComparison.Ordinal));
        Assert.Contains(problems, problem => problem.Contains("reviewer 'ghost' has no file in content/authors/", StringComparison.Ordinal));
    }

    [Fact]
    public void A_correct_file_has_no_problems()
    {
        using var folder = new TemporaryContentFolder();
        folder.AddFile("authors/founder.md", ContentFixtures.Author("founder"));
        folder.AddFile("glossary/good-term.md", ContentFixtures.PublishedGlossaryTerm("good-term", author: "founder", reviewer: "founder"));

        Assert.Empty(ProblemsIn(folder));
    }

    private static List<string> ProblemsIn(TemporaryContentFolder folder)
    {
        var documents = ContentLibrary.Load(folder.FolderPath);
        var authorSlugs = ContentLibrary.SlugsIn(documents, "authors");
        return documents.SelectMany(document => ContentFileChecker.FindProblems(document, Validator, authorSlugs)).ToList();
    }
}
