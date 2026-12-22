namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>Reads the page type from the path alone, by the URL scheme of section 5 of <c>docs/01-decisions.md</c>.</summary>
public static class CrawlPageTypeClassifier
{
    private const string ComparisonSeparator = "-vs-";

    /// <summary>
    /// Page types whose pages are programmatic and so always have a stored index state (playbook section 2.1). Every other
    /// type is cohort 0: indexable when published. A marketplace comparison has no stored state either: the page applies the
    /// gate of playbook section 2.2 itself (task WEB-038), and its own tests cover that.
    /// </summary>
    private static readonly HashSet<CrawlPageType> ProgrammaticTypes =
    [
        CrawlPageType.Item,
        CrawlPageType.Variant,
        CrawlPageType.Case,
        CrawlPageType.Collection,
        CrawlPageType.ItemList,
        CrawlPageType.Marketplace,
        CrawlPageType.Index,
        CrawlPageType.Movers,
        CrawlPageType.Statistics,
        CrawlPageType.Release,
    ];

    public static bool IsProgrammatic(CrawlPageType pageType) => ProgrammaticTypes.Contains(pageType);

    /// <summary>Classifies a path; a query string is ignored.</summary>
    public static CrawlPageType Classify(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var segments = path.Split('?')[0].Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0)
        {
            return CrawlPageType.Home;
        }

        return segments[0] switch
        {
            "marketplaces" => HubOr(segments, segments[^1].Contains(ComparisonSeparator, StringComparison.Ordinal) ? CrawlPageType.Comparison : CrawlPageType.Marketplace),
            "indexes" => HubOr(segments, CrawlPageType.Index),
            "statistics" => HubOr(segments, CrawlPageType.Statistics),
            "learn" => HubOr(segments, CrawlPageType.Article),
            "glossary" => HubOr(segments, CrawlPageType.GlossaryTerm),
            "methodology" => HubOr(segments, CrawlPageType.Methodology),
            "currencies" => HubOr(segments, CrawlPageType.Other),
            "legal" => segments.Length == 2 ? CrawlPageType.Legal : CrawlPageType.Other,
            "authors" => segments.Length == 2 ? CrawlPageType.Company : CrawlPageType.Other,
            "about" or "press" or "contact" or "pricing" => segments.Length == 1 ? CrawlPageType.Company : CrawlPageType.Other,
            "account" or "api" or "embed" or "errors" or "go" or "owner" or "play" or "profiles" or "search" or "share" or "sitemaps" or "style-guide" => CrawlPageType.Other,

            // Every other first segment is a game (decision URL-1: each game reuses the same templates).
            _ => ClassifyGamePath(segments),
        };
    }

    private static CrawlPageType HubOr(string[] segments, CrawlPageType detailType) => segments.Length switch
    {
        1 => CrawlPageType.Hub,
        2 => detailType,
        _ => CrawlPageType.Other,
    };

    private static CrawlPageType ClassifyGamePath(string[] segments)
    {
        if (segments.Length == 1)
        {
            // A file at the root, such as /robots.txt, is not a game.
            return segments[0].Contains('.', StringComparison.Ordinal) ? CrawlPageType.Other : CrawlPageType.GameHub;
        }

        return segments[1] switch
        {
            "items" => segments.Length switch
            {
                3 => CrawlPageType.Item,
                4 => CrawlPageType.Variant,
                _ => CrawlPageType.Other,
            },
            "cases" => HubOr(segments[1..], CrawlPageType.Case),
            "collections" => HubOr(segments[1..], CrawlPageType.Collection),
            "movers" => HubOr(segments[1..], CrawlPageType.Movers),
            "updates" => HubOr(segments[1..], CrawlPageType.Release),
            "tools" => HubOr(segments[1..], CrawlPageType.Tool),
            "all-items" => segments.Length == 2 ? CrawlPageType.AllItems : CrawlPageType.Other,
            _ => segments.Length <= 3 ? CrawlPageType.ItemList : CrawlPageType.Other,
        };
    }
}
