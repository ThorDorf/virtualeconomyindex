namespace VirtualEconomyIndex.Web.Pages.Methodology.Pages;

/// <summary>The fixed URL paths of the methodology pages (decisions section 5) and of the pages they link to.</summary>
public static class MethodologyPaths
{
    /// <summary>The methodology hub.</summary>
    public const string Hub = "/methodology/";

    /// <summary>The page about where the prices come from.</summary>
    public const string DataSourcesSlug = "data-sources";

    /// <summary>The path of the page of one metric: <c>/methodology/{metricSlug}/</c>.</summary>
    public static string Metric(string metricSlug)
    {
        ArgumentException.ThrowIfNullOrEmpty(metricSlug);
        return Hub + metricSlug + "/";
    }

    /// <summary>The path of a glossary term: <c>/glossary/{termSlug}/</c>.</summary>
    public static string GlossaryTerm(string termSlug)
    {
        ArgumentException.ThrowIfNullOrEmpty(termSlug);
        return "/glossary/" + termSlug + "/";
    }

    /// <summary>The path of a tool: <c>/{gameSlug}/tools/{toolSlug}/</c>.</summary>
    public static string Tool(string gameSlug, string toolSlug)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);
        ArgumentException.ThrowIfNullOrEmpty(toolSlug);
        return "/" + gameSlug + "/tools/" + toolSlug + "/";
    }
}
