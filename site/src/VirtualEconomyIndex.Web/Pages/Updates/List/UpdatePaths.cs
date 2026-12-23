namespace VirtualEconomyIndex.Web.Pages.Updates.List;

/// <summary>The paths of the update pages (decisions section 5).</summary>
public static class UpdatePaths
{
    public static string List(string gameSlug) => "/" + gameSlug + "/updates/";

    public static string Update(string gameSlug, string updateSlug) => List(gameSlug) + updateSlug + "/";
}
