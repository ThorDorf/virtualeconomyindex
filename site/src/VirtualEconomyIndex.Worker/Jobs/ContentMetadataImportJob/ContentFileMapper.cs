using System.Globalization;
using System.Text.RegularExpressions;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.ContentMetadataImportJob;

/// <summary>
/// Maps the front matter of one file to the values of a <c>content_pages</c> row. Pure: no file and no database. The folder
/// and the <c>type</c> decide the content type and the address (ING-046 step 3).
/// </summary>
public static partial class ContentFileMapper
{
    public const string AllGamesValue = "all";

    private const int TitleMaximumLength = 200;
    private const int DescriptionMaximumLength = 320;
    private const int SlugMaximumLength = 80;
    private const string DraftStatus = "draft";
    private const string PublishedStatus = "published";
    private const string DateFormat = "yyyy-MM-dd";

    /// <summary>The folder of the company pages: <c>pages/about.md</c> is served at <c>/about/</c> (WEB-010).</summary>
    private const string PagesFolder = "pages";

    /// <summary>The folder of the press page (<c>press/index.md</c>, served at <c>/press/</c>) and of the press notes below it (WEB-051).</summary>
    private const string PressFolder = "press";

    /// <summary>The slug of a hub file such as <c>methodology/index.md</c>, served at <c>/methodology/</c>.</summary>
    private const string HubSlug = "index";

    /// <param name="relativePath">The path below the content folder with forward slashes, for example <c>articles/how-prices-work.md</c>.</param>
    /// <param name="frontMatter">The parsed front matter.</param>
    /// <param name="todayUtc">Used as <c>updated_on</c> of a draft that has neither <c>updated</c> nor <c>published</c>.</param>
    public static ContentFileMapping Map(string relativePath, ContentFrontMatter frontMatter, DateOnly todayUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        ArgumentNullException.ThrowIfNull(frontMatter);

        var folder = relativePath.Contains('/', StringComparison.Ordinal) ? relativePath[..relativePath.IndexOf('/', StringComparison.Ordinal)] : string.Empty;
        var type = frontMatter.Type?.Trim();

        // Tool text, and static page text outside the folders pages/ and press/, belongs to pages of other workstreams.
        if (string.Equals(type, "tool", StringComparison.Ordinal)
            || (string.Equals(type, "page", StringComparison.Ordinal) && folder is not (PagesFolder or PressFolder)))
        {
            return ContentFileMapping.Skipped();
        }

        var missing = new List<string>();
        Require(missing, "title", frontMatter.Title);
        Require(missing, "slug", frontMatter.Slug);
        Require(missing, "description", frontMatter.Description);
        Require(missing, "type", type);
        Require(missing, "status", frontMatter.Status);
        Require(missing, "game", frontMatter.Game);
        if (missing.Count > 0)
        {
            return ContentFileMapping.Invalid($"Required fields are missing: {string.Join(", ", missing)}.");
        }

        var slug = frontMatter.Slug!.Trim();
        if (slug.Length > SlugMaximumLength || !SlugPattern().IsMatch(slug))
        {
            return ContentFileMapping.Invalid($"The slug '{slug}' is not lower case words joined by hyphens, at most {SlugMaximumLength} characters.");
        }

        var title = frontMatter.Title!.Trim();
        var description = frontMatter.Description!.Trim();
        if (title.Length > TitleMaximumLength || description.Length > DescriptionMaximumLength)
        {
            return ContentFileMapping.Invalid($"The title may have at most {TitleMaximumLength} and the description at most {DescriptionMaximumLength} characters.");
        }

        var status = frontMatter.Status!.Trim();
        if (status != DraftStatus && status != PublishedStatus)
        {
            return ContentFileMapping.Invalid($"The status '{status}' is neither '{DraftStatus}' nor '{PublishedStatus}'.");
        }

        var isDraft = status == DraftStatus;
        var gameSlug = frontMatter.Game!.Trim();
        var isForAllGames = gameSlug == AllGamesValue;

        var contentTypeAndPath = MapTypeAndPath(folder, type!, slug, gameSlug, isForAllGames);
        if (contentTypeAndPath.Problem is not null)
        {
            return ContentFileMapping.Invalid(contentTypeAndPath.Problem);
        }

        if (!TryParseDate(frontMatter.Published, out var publishedOn) || !TryParseDate(frontMatter.Updated, out var updatedOn))
        {
            return ContentFileMapping.Invalid($"The dates 'published' and 'updated' must be written {DateFormat} or left empty.");
        }

        if (!isDraft && (publishedOn is null || updatedOn is null))
        {
            return ContentFileMapping.Invalid("A published file needs the dates 'published' and 'updated'.");
        }

        return new ContentFileMapping(
            ContentFileMappingOutcome.Mapped,
            null,
            contentTypeAndPath.ContentType,
            contentTypeAndPath.UrlPath,
            title,
            description,
            string.IsNullOrWhiteSpace(frontMatter.Author) ? null : frontMatter.Author.Trim(),
            isForAllGames ? null : gameSlug,
            contentTypeAndPath.RelatedEntityType,
            publishedOn,
            updatedOn ?? publishedOn ?? todayUtc,
            isDraft);
    }

    private static (ContentType ContentType, string UrlPath, string? RelatedEntityType, string? Problem) MapTypeAndPath(
        string folder,
        string type,
        string slug,
        string gameSlug,
        bool isForAllGames)
    {
        if (folder == "authors")
        {
            return (ContentType.Author, $"/authors/{slug}/", null, null);
        }

        if (folder == "legal")
        {
            return (ContentType.Legal, $"/legal/{slug}/", null, null);
        }

        if (folder == PagesFolder && type == "page")
        {
            return (ContentType.Page, $"/{slug}/", null, null);
        }

        if (folder == PressFolder && type == "page")
        {
            return (ContentType.Page, slug == HubSlug ? "/press/" : $"/press/{slug}/", null, null);
        }

        switch (type)
        {
            case "article":
            case "guide":
                return (ContentType.Article, $"/learn/{slug}/", null, null);
            case "glossary":
                return (ContentType.GlossaryTerm, $"/glossary/{slug}/", null, null);
            case "methodology":
                return (ContentType.Methodology, slug == HubSlug ? "/methodology/" : $"/methodology/{slug}/", null, null);
            case "marketplace":
                return (ContentType.MarketplaceProfile, $"/marketplaces/{slug}/", "Marketplace", null);
            case "statistics":
                return (ContentType.Statistics, $"/statistics/{slug}/", null, null);
            case "update":
                return isForAllGames
                    ? (default, string.Empty, null, "An update page belongs to one game: 'game' must name a game, not 'all'.")
                    : (ContentType.Update, $"/{gameSlug}/updates/{slug}/", null, null);
            default:
                return (default, string.Empty, null, $"The type '{type}' is not known.");
        }
    }

    private static void Require(List<string> missing, string name, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            missing.Add(name);
        }
    }

    /// <summary>An empty value is allowed (null); a value that is not a date written <c>yyyy-MM-dd</c> is not.</summary>
    private static bool TryParseDate(string? text, out DateOnly? date)
    {
        date = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (DateOnly.TryParseExact(text.Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            date = parsed;
            return true;
        }

        return false;
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex SlugPattern();
}
