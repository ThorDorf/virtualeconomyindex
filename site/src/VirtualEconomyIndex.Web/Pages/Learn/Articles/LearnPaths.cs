namespace VirtualEconomyIndex.Web.Pages.Learn.Articles;

/// <summary>The fixed URL paths of the learn pages (decisions section 5) and of the pages they link to.</summary>
public static class LearnPaths
{
    /// <summary>The learn hub.</summary>
    public const string Hub = "/learn/";

    /// <summary>The path of one article: <c>/learn/{articleSlug}/</c>.</summary>
    public static string Article(string articleSlug)
    {
        ArgumentException.ThrowIfNullOrEmpty(articleSlug);
        return Hub + articleSlug + "/";
    }

    /// <summary>The path of an author page: <c>/authors/{authorSlug}/</c>.</summary>
    public static string Author(string authorSlug)
    {
        ArgumentException.ThrowIfNullOrEmpty(authorSlug);
        return "/authors/" + authorSlug + "/";
    }
}
