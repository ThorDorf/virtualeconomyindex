namespace VirtualEconomyIndex.Web.Pages.Stories;

public static class StoryPaths
{
    /// <summary>The page that opens on the newest story.</summary>
    public const string Newest = "/stories/";

    public static string Of(string storySlug) => $"{Newest}{storySlug}/";
}
