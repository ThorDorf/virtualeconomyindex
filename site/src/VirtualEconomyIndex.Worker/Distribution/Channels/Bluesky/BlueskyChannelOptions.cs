namespace VirtualEconomyIndex.Worker.Distribution.Channels.Bluesky;

/// <summary><c>Distribution:Channels:Bluesky</c>. The app password arrives as an environment variable.</summary>
public sealed class BlueskyChannelOptions
{
    public const string SectionName = "Distribution:Channels:Bluesky";

    public Uri ServiceUrl { get; set; } = new("https://bsky.social/");

    /// <summary>The name of the account, such as <c>virtualeconomyindex.bsky.social</c>.</summary>
    public string Handle { get; set; } = string.Empty;

    public string ApplicationPassword { get; set; } = string.Empty;

    /// <summary>The words on the link in our reply below the post.</summary>
    public string LinkTitle { get; set; } = "See the live price";

    /// <summary>
    /// Hashtags that search and feeds read and nobody sees, by the visible one, such as the long name of a game beside its short one.
    /// </summary>
    public Dictionary<string, List<string>> HiddenHashtags { get; set; } = new(StringComparer.Ordinal);
}
