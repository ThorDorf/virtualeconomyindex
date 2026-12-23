using System.Text;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Jobs.ContentMetadataImportJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ContentMetadataImportJob;

/// <summary>ING-046 step 2 to 4: the front matter reader and the mapping of a file to a <c>content_pages</c> row. No database.</summary>
public sealed class ContentFileMapperTests
{
    private static readonly DateOnly Today = new(2027, 1, 1);

    [Theory]
    [InlineData("articles/a.md", "article", "all", ContentType.Article, "/learn/a/")]
    [InlineData("articles/a.md", "guide", "all", ContentType.Article, "/learn/a/")]
    [InlineData("glossary/a.md", "glossary", "all", ContentType.GlossaryTerm, "/glossary/a/")]
    [InlineData("methodology/a.md", "methodology", "all", ContentType.Methodology, "/methodology/a/")]
    [InlineData("marketplaces/a.md", "marketplace", "all", ContentType.MarketplaceProfile, "/marketplaces/a/")]
    [InlineData("updates/a.md", "update", "cs2", ContentType.Update, "/cs2/updates/a/")]
    [InlineData("statistics/a.md", "statistics", "cs2", ContentType.Statistics, "/statistics/a/")]
    [InlineData("authors/a.md", "author", "all", ContentType.Author, "/authors/a/")]
    [InlineData("legal/a.md", "legal", "all", ContentType.Legal, "/legal/a/")]
    [InlineData("pages/a.md", "page", "all", ContentType.Page, "/a/")]
    public void EachTypeMapsToItsContentTypeAndAddress(string path, string type, string game, ContentType expectedType, string expectedUrlPath)
    {
        var mapping = ContentFileMapper.Map(path, Valid(type, game), Today);

        Assert.Equal(ContentFileMappingOutcome.Mapped, mapping.Outcome);
        Assert.Equal(expectedType, mapping.ContentType);
        Assert.Equal(expectedUrlPath, mapping.UrlPath);
        Assert.Equal(game == "all" ? null : game, mapping.GameSlug);
        Assert.Equal(new DateOnly(2026, 12, 1), mapping.PublishedOn);
        Assert.False(mapping.IsDraft);
    }

    [Fact]
    public void AMarketplaceProfileCarriesTheRelatedEntityType()
    {
        var mapping = ContentFileMapper.Map("marketplaces/a.md", Valid("marketplace", "all"), Today);

        Assert.Equal("Marketplace", mapping.RelatedEntityType);
    }

    [Fact]
    public void TheFolderDecidesForAuthorsAndLegalPagesWhateverTheType()
    {
        Assert.Equal(ContentType.Author, ContentFileMapper.Map("authors/a.md", Valid("page", "all") with { Type = "article" }, Today).ContentType);
        Assert.Equal(ContentType.Legal, ContentFileMapper.Map("legal/a.md", Valid("page", "all") with { Type = "article" }, Today).ContentType);
    }

    [Fact]
    public void TheMethodologyIndexFileIsTheMethodologyHub()
    {
        var mapping = ContentFileMapper.Map("methodology/index.md", Valid("methodology", "all") with { Slug = "index" }, Today);

        Assert.Equal("/methodology/", mapping.UrlPath);
    }

    [Theory]
    [InlineData("press/index.md", "index", "/press/")]
    [InlineData("press/2026-12-22-new-case.md", "2026-12-22-new-case", "/press/2026-12-22-new-case/")]
    public void ThePressFolderHoldsThePressPageAndItsNotes(string path, string slug, string urlPath)
    {
        var mapping = ContentFileMapper.Map(path, Valid("page", "all") with { Slug = slug }, Today);

        Assert.Equal(urlPath, mapping.UrlPath);
        Assert.Equal(ContentType.Page, mapping.ContentType);
    }

    [Theory]
    [InlineData("tools/a.md", "tool")]
    [InlineData("tools/a.md", "page")]
    [InlineData("articles/a.md", "page")]
    public void ToolTextAndStaticPageTextOfOtherFoldersIsSkipped(string path, string type)
    {
        var mapping = ContentFileMapper.Map(path, new ContentFrontMatter { Type = type }, Today);

        Assert.Equal(ContentFileMappingOutcome.Skipped, mapping.Outcome);
    }

    [Fact]
    public void ADraftWithoutDatesGetsTodayAsTheUpdateDate()
    {
        var mapping = ContentFileMapper.Map("legal/a.md", Valid("legal", "all") with { Status = "draft", Published = "", Updated = "" }, Today);

        Assert.True(mapping.IsDraft);
        Assert.Null(mapping.PublishedOn);
        Assert.Equal(Today, mapping.UpdatedOn);
    }

    [Theory]
    [InlineData("title")]
    [InlineData("slug")]
    [InlineData("description")]
    [InlineData("type")]
    [InlineData("status")]
    [InlineData("game")]
    public void AMissingRequiredFieldIsInvalid(string field)
    {
        var frontMatter = field switch
        {
            "title" => Valid("article", "all") with { Title = " " },
            "slug" => Valid("article", "all") with { Slug = null },
            "description" => Valid("article", "all") with { Description = "" },
            "type" => Valid("article", "all") with { Type = null },
            "status" => Valid("article", "all") with { Status = null },
            _ => Valid("article", "all") with { Game = null },
        };

        var mapping = ContentFileMapper.Map("articles/a.md", frontMatter, Today);

        Assert.Equal(ContentFileMappingOutcome.Invalid, mapping.Outcome);
        Assert.Contains(field, mapping.Problem, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnknownTypeIsInvalid()
    {
        var mapping = ContentFileMapper.Map("articles/a.md", Valid("podcast", "all"), Today);

        Assert.Equal(ContentFileMappingOutcome.Invalid, mapping.Outcome);
    }

    [Fact]
    public void AnUpdatePageForAllGamesIsInvalid()
    {
        Assert.Equal(ContentFileMappingOutcome.Invalid, ContentFileMapper.Map("updates/a.md", Valid("update", "all"), Today).Outcome);
    }

    [Theory]
    [InlineData("Not A Slug")]
    [InlineData("-leading")]
    [InlineData("../escape")]
    public void ASlugThatIsNotHyphenatedLowerCaseIsInvalid(string slug)
    {
        Assert.Equal(ContentFileMappingOutcome.Invalid, ContentFileMapper.Map("articles/a.md", Valid("article", "all") with { Slug = slug }, Today).Outcome);
    }

    [Fact]
    public void APublishedFileNeedsBothDatesAndEveryDateMustBeWellFormed()
    {
        Assert.Equal(ContentFileMappingOutcome.Invalid, ContentFileMapper.Map("articles/a.md", Valid("article", "all") with { Updated = "" }, Today).Outcome);
        Assert.Equal(ContentFileMappingOutcome.Invalid, ContentFileMapper.Map("articles/a.md", Valid("article", "all") with { Published = "1 December 2026" }, Today).Outcome);
        Assert.Equal(ContentFileMappingOutcome.Invalid, ContentFileMapper.Map("articles/a.md", Valid("article", "all") with { Status = "live" }, Today).Outcome);
    }

    [Fact]
    public void TheReaderReadsTheBlockAndNeverTheBody()
    {
        const string file = "\uFEFF---\ntitle: \"A title\"\nslug: a-title\nmachine-assisted: true\ntakeaways:\n  - one\n  - two\nsources:\n  - title: S\n    url: https://example.com/\nunknown-field: ignored\n---\n\nBODY-TEXT-MARKER\n";

        var frontMatter = ContentFrontMatterReader.Read(Encoding.UTF8.GetBytes(file), out var problem);

        Assert.Null(problem);
        Assert.NotNull(frontMatter);
        Assert.Equal("A title", frontMatter.Title);
        Assert.True(frontMatter.MachineAssisted);
        Assert.Equal(2, frontMatter.Takeaways!.Count);
        Assert.Equal("https://example.com/", frontMatter.Sources![0].Url);
    }

    [Theory]
    [InlineData("no front matter here\n")]
    [InlineData("---\ntitle: never closed\n")]
    [InlineData("---\n---\nbody\n")]
    [InlineData("---\ntitle: [unclosed\n---\nbody\n")]
    public void AFileWithoutAReadableFrontMatterBlockReportsAProblem(string file)
    {
        var frontMatter = ContentFrontMatterReader.Read(Encoding.UTF8.GetBytes(file), out var problem);

        Assert.Null(frontMatter);
        Assert.False(string.IsNullOrEmpty(problem));
    }

    [Fact]
    public void WorkingMaterialIsNeverListed()
    {
        var directory = Directory.CreateTempSubdirectory("content-list-").FullName;
        try
        {
            foreach (var path in new[] { "articles/a.md", "articles/README.md", "_templates/article.md", "articles/_draft.md", "articles/b.txt", "legal/cookie-register.json", "README.md" })
            {
                var fullPath = Path.Combine(directory, path);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                File.WriteAllText(fullPath, "x");
            }

            var listed = VirtualEconomyIndex.Worker.Jobs.ContentMetadataImportJob.ContentMetadataImportJob.ListPublishableFiles(directory);

            Assert.Equal(["articles/a.md"], listed);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    /// <summary>
    /// Guards the live site: a published file of the repository's content folder that the import rejects keeps its page at
    /// 404 in production (2026-12-20: terms, accessibility and data sources without an <c>updated</c> date).
    /// </summary>
    [Fact]
    public void EveryPublishedFileOfTheContentFolderMapsWithoutProblems()
    {
        var directory = Path.Combine(FindRepositoryRoot(), "content");
        var problems = new List<string>();
        foreach (var relativePath in VirtualEconomyIndex.Worker.Jobs.ContentMetadataImportJob.ContentMetadataImportJob.ListPublishableFiles(directory))
        {
            var frontMatter = ContentFrontMatterReader.Read(File.ReadAllBytes(Path.Combine(directory, relativePath)), out var problem);
            if (frontMatter is null)
            {
                problems.Add($"{relativePath}: {problem}");
                continue;
            }

            if (frontMatter.Status?.Trim() != "published")
            {
                continue;
            }

            var mapping = ContentFileMapper.Map(relativePath, frontMatter, Today);
            if (mapping.Outcome == ContentFileMappingOutcome.Invalid)
            {
                problems.Add($"{relativePath}: {mapping.Problem}");
            }
        }

        Assert.Empty(problems);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CLAUDE.md")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }

    private static ContentFrontMatter Valid(string type, string game) => new()
    {
        Title = "A title",
        Slug = "a",
        Description = "A description of the page.",
        Type = type,
        Status = "published",
        Game = game,
        Author = "editorial-team",
        Published = "2026-12-01",
        Updated = "2026-12-02",
    };
}
