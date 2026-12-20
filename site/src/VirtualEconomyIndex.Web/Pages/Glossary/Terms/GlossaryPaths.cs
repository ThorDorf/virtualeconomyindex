namespace VirtualEconomyIndex.Web.Pages.Glossary.Terms;

/// <summary>The fixed URL paths of the glossary (decisions section 5).</summary>
public static class GlossaryPaths
{
    /// <summary>The glossary hub.</summary>
    public const string Hub = "/glossary/";

    /// <summary>The parent of the footer entry: the learn hub.</summary>
    public const string LearnHub = "/learn/";

    /// <summary>The path of one term: <c>/glossary/{termSlug}/</c>.</summary>
    public static string Term(string termSlug)
    {
        ArgumentException.ThrowIfNullOrEmpty(termSlug);
        return Hub + termSlug + "/";
    }

    /// <summary>The path of a tool: <c>/{gameSlug}/tools/{toolSlug}/</c>.</summary>
    public static string Tool(string gameSlug, string toolSlug)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);
        ArgumentException.ThrowIfNullOrEmpty(toolSlug);
        return "/" + gameSlug + "/tools/" + toolSlug + "/";
    }
}
