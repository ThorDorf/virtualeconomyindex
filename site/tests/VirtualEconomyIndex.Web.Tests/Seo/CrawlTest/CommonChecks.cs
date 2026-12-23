using System.Globalization;
using System.Net;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>
/// The lines of playbook section 11.2 "Common to every page type" that a response can prove. The name of each method is
/// the name of its rule in a <see cref="CrawlFailure"/> and in <see cref="KnownFailures"/>.
/// </summary>
public static class CommonChecks
{
    public const string PublicOrigin = "https://virtualeconomyindex.com";

    private const string SiteName = "Virtual Economy Index";
    private const string BrandSuffix = " - " + SiteName;
    private const int MinimumTitleLength = 30;
    private const int MaximumTitleLength = 60;
    private const int MinimumDescriptionLength = 120;
    private const int MaximumDescriptionLength = 155;

    /// <summary>
    /// The types of playbook section 5.8. A retired rich result is named by the schema.org types its markup used: book
    /// actions, course information, claim review, estimated salary, learning video, special announcement, vehicle listing
    /// and practice problems. <c>SoftwareApplication</c> is refused by section 5.1.
    /// </summary>
    private static readonly string[] ForbiddenTypes =
    [
        "FAQPage", "HowTo", "SearchAction", "Book", "ReadAction", "BorrowAction", "Course", "CourseInstance", "ClaimReview",
        "Occupation", "OccupationAggregationByEmployer", "LearningResource", "SpecialAnnouncement", "Vehicle", "Car", "Quiz",
        "SoftwareApplication",
    ];

    private static readonly string[] ForbiddenProperties = ["potentialAction", "review", "aggregateRating"];

    private static readonly string[] ImageSizeAttributes = ["width", "height"];

    /// <summary>The page types whose <c>og:type</c> is <c>article</c> (playbook section 3.7).</summary>
    private static readonly HashSet<CrawlPageType> OpenGraphArticleTypes =
        [CrawlPageType.Article, CrawlPageType.Statistics, CrawlPageType.Release];

    /// <summary>The page types whose structured data must carry <c>dateModified</c> (playbook sections 5.1, 5.4 and 5.5).</summary>
    private static readonly HashSet<CrawlPageType> TypesWithModifiedDate =
    [
        CrawlPageType.Item, CrawlPageType.Variant, CrawlPageType.Case, CrawlPageType.Collection, CrawlPageType.ItemList,
        CrawlPageType.Movers, CrawlPageType.Index, CrawlPageType.Statistics, CrawlPageType.Article, CrawlPageType.Release,
        CrawlPageType.Methodology, CrawlPageType.Marketplace, CrawlPageType.Comparison, CrawlPageType.Tool,
    ];

    /// <summary>Exactly one title of 30 to 60 characters (section 3.1).</summary>
    public static IReadOnlyList<CrawlFailure> Title(CrawledPage page) => Check(page, nameof(Title), (document, fail) =>
    {
        var titles = document.QuerySelectorAll("head > title");
        if (titles.Length != 1)
        {
            fail($"{titles.Length} title elements");
            return;
        }

        // The answer of a tool names an item of any length and is in no search result.
        if (page.IsToolAnswer)
        {
            return;
        }

        CheckLength(titles[0].TextContent, MinimumTitleLength, MaximumTitleLength, fail);
    });

    /// <summary>Exactly one meta description of 120 to 155 characters (section 3.1).</summary>
    public static IReadOnlyList<CrawlFailure> Description(CrawledPage page) => Check(page, nameof(Description), (document, fail) =>
    {
        var descriptions = document.QuerySelectorAll("meta[name='description']");
        if (descriptions.Length != 1)
        {
            fail($"{descriptions.Length} meta descriptions");
            return;
        }

        if (page.IsToolAnswer)
        {
            return;
        }

        CheckLength(descriptions[0].GetAttribute("content") ?? string.Empty, MinimumDescriptionLength, MaximumDescriptionLength, fail);
    });

    /// <summary>Exactly one H1 and no skipped heading level (section 3.1).</summary>
    public static IReadOnlyList<CrawlFailure> Headings(CrawledPage page) => Check(page, nameof(Headings), (document, fail) =>
    {
        var headings = document.QuerySelectorAll("h1, h2, h3, h4, h5, h6");
        var mainHeadingCount = headings.Count(heading => Level(heading) == 1);
        if (mainHeadingCount != 1)
        {
            fail($"{mainHeadingCount} H1 elements");
        }

        // Without this start value a page whose first heading is an H3 would pass.
        var previousLevel = 1;
        foreach (var heading in headings)
        {
            var level = Level(heading);
            if (level > previousLevel + 1)
            {
                fail($"H{level} '{heading.TextContent.Trim()}' follows H{previousLevel}");
            }

            previousLevel = level;
        }

        static int Level(IElement heading) => heading.LocalName[1] - '0';
    });

    /// <summary>One absolute canonical that names the page itself, or the bare address of one with other parameters (section 3.6).</summary>
    public static IReadOnlyList<CrawlFailure> Canonical(CrawledPage page) => Check(page, nameof(Canonical), (document, fail) =>
    {
        var canonicals = document.QuerySelectorAll("link[rel='canonical']").Select(link => link.GetAttribute("href")).ToList();
        var expected = PublicOrigin + page.ExpectedCanonicalPath;
        if (canonicals.Count != 1 || canonicals[0] != expected)
        {
            fail($"expected '{expected}', found '{string.Join("', '", canonicals)}'");
        }
    });

    /// <summary>
    /// The robots meta of the stored state (the table of section 2.1). A hand-written page has no stored state and is
    /// indexable; a programmatic page without one must not be served. The answer of a tool may also be kept out of search
    /// results: its canonical is the bare address either way (<see cref="Canonical"/>).
    /// </summary>
    public static IReadOnlyList<CrawlFailure> Robots(CrawledPage page) => Check(page, nameof(Robots), (document, fail) =>
    {
        if (page.StoredState is null && CrawlPageTypeClassifier.IsProgrammatic(page.PageType))
        {
            fail("a programmatic page without a stored index state answers 200");
            return;
        }

        if (page.StoredState == IndexState.Hidden)
        {
            fail("a Hidden page answers 200");
            return;
        }

        var expected = page.StoredState == IndexState.NoIndex ? "noindex, follow" : "index, follow, max-image-preview:large";
        var directives = document.QuerySelectorAll("meta[name='robots']").Select(meta => meta.GetAttribute("content")).ToList();
        if (page.IsToolAnswer && directives is ["noindex, follow"])
        {
            return;
        }

        if (directives.Count != 1 || directives[0] != expected)
        {
            fail($"stored state {page.StoredState?.ToString() ?? "none"}: expected '{expected}', found '{string.Join("', '", directives)}'");
        }
    });

    /// <summary>The visible breadcrumb equals the names of the <c>BreadcrumbList</c>; only the home page has none (section 6.3).</summary>
    public static IReadOnlyList<CrawlFailure> Breadcrumb(CrawledPage page) => Check(page, nameof(Breadcrumb), (document, fail) =>
    {
        var visible = document.QuerySelectorAll("nav.breadcrumb li").Select(entry => entry.TextContent.Trim()).ToList();
        var marked = JsonLdReader.TopLevelNodes(document)
            .Where(node => JsonLdReader.HasType(node, "BreadcrumbList"))
            .SelectMany(node => node["itemListElement"] as System.Text.Json.Nodes.JsonArray ?? [])
            .Select(entry => JsonLdReader.Text(entry?["name"]) ?? string.Empty)
            .ToList();
        if (visible.Count == 0 && page.PageType != CrawlPageType.Home)
        {
            fail("no visible breadcrumb");
        }
        else if (!visible.SequenceEqual(marked, StringComparer.Ordinal))
        {
            fail($"visible '{string.Join(" > ", visible)}', BreadcrumbList '{string.Join(" > ", marked)}'");
        }
    });

    /// <summary>One valid JSON-LD script with one <c>BreadcrumbList</c> (none on the home page) and nothing of section 5.8.</summary>
    public static IReadOnlyList<CrawlFailure> StructuredData(CrawledPage page) => Check(page, nameof(StructuredData), (document, fail) =>
    {
        var scripts = document.QuerySelectorAll(JsonLdReader.ScriptSelector);
        if (scripts.Length != 1)
        {
            fail($"{scripts.Length} JSON-LD scripts");
            return;
        }

        if (!JsonLdReader.TryParse(scripts[0].TextContent, out _))
        {
            fail("the JSON-LD is not valid JSON");
            return;
        }

        var objects = JsonLdReader.AllObjects(document).ToList();
        var breadcrumbCount = objects.Count(node => JsonLdReader.HasType(node, "BreadcrumbList"));
        var expectedBreadcrumbCount = page.PageType == CrawlPageType.Home ? 0 : 1;
        if (breadcrumbCount != expectedBreadcrumbCount)
        {
            fail($"{breadcrumbCount} BreadcrumbList nodes, expected {expectedBreadcrumbCount}");
        }

        foreach (var type in objects.SelectMany(JsonLdReader.Types).Intersect(ForbiddenTypes, StringComparer.Ordinal))
        {
            fail($"forbidden type {type}");
        }

        foreach (var property in objects.SelectMany(node => node.Select(entry => entry.Key)).Intersect(ForbiddenProperties, StringComparer.Ordinal))
        {
            fail($"forbidden property {property}");
        }
    });

    /// <summary>The Open Graph and social card fields of section 3.7.</summary>
    public static IReadOnlyList<CrawlFailure> OpenGraph(CrawledPage page) => Check(page, nameof(OpenGraph), (document, fail) =>
    {
        var title = document.QuerySelector("head > title")?.TextContent ?? string.Empty;
        if (title.EndsWith(BrandSuffix, StringComparison.Ordinal))
        {
            title = title[..^BrandSuffix.Length];
        }

        var isArticle = OpenGraphArticleTypes.Contains(page.PageType);
        Expect("property", "og:site_name", SiteName);
        Expect("property", "og:type", isArticle ? "article" : "website");
        Expect("property", "og:title", title);
        Expect("property", "og:description", document.QuerySelector("meta[name='description']")?.GetAttribute("content"));
        Expect("property", "og:url", document.QuerySelector("link[rel='canonical']")?.GetAttribute("href"));
        Expect("property", "og:image:width", "1200");
        Expect("property", "og:image:height", "630");
        Expect("property", "og:locale", "en_US");
        Expect("name", "twitter:card", "summary_large_image");
        ExpectPresent("og:image:alt");
        if (ExpectPresent("og:image") is { } image && !image.StartsWith("https://", StringComparison.Ordinal))
        {
            fail($"og:image '{image}' is not absolute");
        }

        if (page.PageType == CrawlPageType.Article)
        {
            ExpectPresent("article:published_time");
            ExpectPresent("article:modified_time");
            ExpectPresent("article:author");
        }

        void Expect(string attribute, string key, string? expected)
        {
            var values = document.QuerySelectorAll($"meta[{attribute}='{key}']").Select(meta => meta.GetAttribute("content")).ToList();
            if (values.Count != 1 || string.IsNullOrEmpty(values[0]) || values[0] != expected)
            {
                fail($"{key}: expected '{expected}', found '{string.Join("', '", values)}'");
            }
        }

        string? ExpectPresent(string key)
        {
            var value = document.QuerySelector($"meta[property='{key}']")?.GetAttribute("content");
            if (string.IsNullOrEmpty(value))
            {
                fail($"{key} is missing");
                return null;
            }

            return value;
        }
    });

    /// <summary>
    /// One content modified time per page (section 4.7): the visible time near the H1 equals <c>Last-Modified</c> and
    /// <c>dateModified</c>. A time shown as a date only is compared as a date. An indexable page must show it (section 3.1).
    /// </summary>
    public static IReadOnlyList<CrawlFailure> Freshness(CrawledPage page) => Check(page, nameof(Freshness), (document, fail) =>
    {
        var lastModifiedText = page.Header("Last-Modified");
        DateTimeOffset? lastModified = TryReadInstant(lastModifiedText, out var parsed) ? parsed : null;
        if (lastModified is null)
        {
            fail($"Last-Modified '{lastModifiedText}'");
        }

        var visibleText = FindFreshnessTime(document)?.GetAttribute("datetime");
        if (visibleText is null)
        {
            if (page.IsIndexable)
            {
                fail("no visible time near the H1 of an indexable page");
            }
        }
        else if (lastModified is not null && !IsSameTime(visibleText, lastModified.Value))
        {
            fail($"visible time '{visibleText}', Last-Modified '{lastModifiedText}'");
        }

        var modifiedDates = JsonLdReader.TopLevelNodes(document)
            .Select(node => JsonLdReader.Text(node["dateModified"]))
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (modifiedDates.Count == 0 && TypesWithModifiedDate.Contains(page.PageType))
        {
            fail("no dateModified in the structured data");
        }

        foreach (var modifiedDate in modifiedDates.Where(date => lastModified is not null && !IsSameTime(date, lastModified.Value)))
        {
            fail($"dateModified '{modifiedDate}', Last-Modified '{lastModifiedText}'");
        }
    });

    /// <summary>A public <c>Cache-Control</c>, an <c>ETag</c> and a 304 to the repeat request (section 4.9).</summary>
    public static IReadOnlyList<CrawlFailure> Caching(CrawledPage page) => Check(page, nameof(Caching), (_, fail) =>
    {
        var cacheControl = page.Header("Cache-Control");
        if (cacheControl?.StartsWith("public", StringComparison.Ordinal) != true)
        {
            fail($"Cache-Control '{cacheControl}'");
        }

        if (string.IsNullOrEmpty(page.Header("ETag")))
        {
            fail("no ETag");
        }
        else if (page.RepeatStatusCode != HttpStatusCode.NotModified)
        {
            fail($"the repeat request with If-None-Match answered {(int?)page.RepeatStatusCode}");
        }
    });

    /// <summary>No cookie on a public page (decision HOST-2).</summary>
    public static IReadOnlyList<CrawlFailure> Cookies(CrawledPage page) => Check(page, nameof(Cookies), (_, fail) =>
    {
        if (page.Header("Set-Cookie") is { } cookie)
        {
            fail($"Set-Cookie '{cookie}'");
        }
    });

    /// <summary>Every image has a width, a height and an <c>alt</c>, which may be empty (section 3.5).</summary>
    public static IReadOnlyList<CrawlFailure> Images(CrawledPage page) => Check(page, nameof(Images), (document, fail) =>
    {
        foreach (var image in document.QuerySelectorAll("img"))
        {
            var missing = ImageSizeAttributes.Where(name => string.IsNullOrWhiteSpace(image.GetAttribute(name))).ToList();
            if (!image.HasAttribute("alt"))
            {
                missing.Add("alt");
            }

            if (missing.Count > 0)
            {
                fail($"image '{image.GetAttribute("src")}' has no {string.Join(", ", missing)}");
            }
        }
    });

    /// <summary>No <c>style</c> attribute or element: the content security policy (<c>style-src 'self'</c>) blocks them.</summary>
    public static IReadOnlyList<CrawlFailure> InlineStyles(CrawledPage page) => Check(page, nameof(InlineStyles), (document, fail) =>
    {
        foreach (var element in document.QuerySelectorAll("[style], style"))
        {
            fail($"{element.LocalName} '{element.ClassName}' has an inline style");
        }
    });

    /// <summary>
    /// Links with a parameter other than <c>page</c> carry <c>rel="nofollow"</c> (playbook section 4.4), so that search engines do not
    /// spend their visits on every range, order and comparison.
    /// </summary>
    public static IReadOnlyList<CrawlFailure> ParameterLinks(CrawledPage page) => Check(page, nameof(ParameterLinks), (document, fail) =>
    {
        foreach (var link in document.QuerySelectorAll("a[href^='/'][href*='?']").Where(IsFollowed))
        {
            var address = link.GetAttribute("href")!;
            if (address.Split('?')[1].Split('#')[0].Split('&').Any(parameter => !parameter.StartsWith("page=", StringComparison.Ordinal)))
            {
                fail($"'{address}' has no rel=\"nofollow\"");
            }
        }
    });

    internal static bool IsFollowed(IElement link) =>
        !(link.GetAttribute("rel") ?? string.Empty).Split(' ').Contains("nofollow", StringComparer.OrdinalIgnoreCase);

    /// <summary>Runs a check on an HTML page; an address that did not answer with a page is the business of <see cref="SiteGraphChecks"/>.</summary>
    internal static IReadOnlyList<CrawlFailure> Check(CrawledPage page, string rule, Action<IHtmlDocument, Action<string>> check)
    {
        ArgumentNullException.ThrowIfNull(page);

        var failures = new List<CrawlFailure>();
        if (page.Document is not null)
        {
            check(page.Document, detail => failures.Add(new CrawlFailure(page.Path, rule, detail)));
        }

        return failures;
    }

    private static void CheckLength(string text, int minimum, int maximum, Action<string> fail)
    {
        if (text.Length < minimum || text.Length > maximum)
        {
            fail($"{text.Length} characters, allowed {minimum} to {maximum}: '{text}'");
        }
    }

    /// <summary>The first time between the start of the main content and its first H2, leaving out the observed times of live prices (section 3.1).</summary>
    private static IElement? FindFreshnessTime(IHtmlDocument document)
    {
        var main = document.QuerySelector("main");
        return main?.QuerySelectorAll("h2, time[datetime]")
            .TakeWhile(element => element.LocalName != "h2")
            .FirstOrDefault(element => element.Closest(".freshness-badge, .price-display") is null);
    }

    private static bool TryReadInstant(string? text, out DateTimeOffset instant) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out instant);

    private static bool IsSameTime(string text, DateTimeOffset expected) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date == DateOnly.FromDateTime(expected.UtcDateTime)
            : TryReadInstant(text, out var instant) && instant == expected;
}
