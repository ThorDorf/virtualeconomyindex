namespace VirtualEconomyIndex.Worker.Distribution.Channels.Bluesky;

/// <summary><c>Distribution:Channels:Bluesky</c>. The app password arrives as an environment variable.</summary>
public sealed class BlueskyChannelOptions
{
    public const string SectionName = "Distribution:Channels:Bluesky";

    public Uri ServiceUrl { get; set; } = new("https://bsky.social/");

    /// <summary>The name of the account, such as <c>virtualeconomyindex.bsky.social</c>.</summary>
    public string Handle { get; set; } = string.Empty;

    public string ApplicationPassword { get; set; } = string.Empty;

    /// <summary>The words under the picture, which opens the page.</summary>
    public string LinkTitle { get; set; } = "See the live price and full graph";
}
