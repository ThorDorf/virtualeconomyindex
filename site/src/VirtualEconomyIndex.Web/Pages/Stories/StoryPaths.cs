namespace VirtualEconomyIndex.Web.Pages.Stories;

public static class StoryPaths
{
    /// <summary>The page with all stories, the newest first.</summary>
    public const string All = "/stories/";

    public static string Of(string storySlug) => $"{All}{storySlug}/";

    /// <summary>A still of the video with its headline, 360 by 640: by it a viewer finds the video again.</summary>
    public static string StillOf(string storySlug) => $"/images/stories/{storySlug}.webp";
}
