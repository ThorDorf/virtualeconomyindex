namespace VirtualEconomyIndex.Worker.Distribution.Channels.X;

/// <summary><c>Distribution:Channels:X</c>. The four keys arrive as environment variables. X charges for every post.</summary>
public sealed class XChannelOptions
{
    public const string SectionName = "Distribution:Channels:X";

    public Uri ServiceUrl { get; set; } = new("https://api.x.com/");

    public string ConsumerKey { get; set; } = string.Empty;

    public string ConsumerSecret { get; set; } = string.Empty;

    public string AccessToken { get; set; } = string.Empty;

    public string AccessTokenSecret { get; set; } = string.Empty;
}
