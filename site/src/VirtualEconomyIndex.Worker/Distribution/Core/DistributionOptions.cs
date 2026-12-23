using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Distribution.Core;

/// <summary>The section <c>Distribution</c>: the switches and limits of every automatic post (growth playbook section 5.1).</summary>
public sealed class DistributionOptions
{
    public const string SectionName = "Distribution";

    /// <summary><c>Distribution:Enabled</c>: false stops every automatic post.</summary>
    public bool Enabled { get; set; }

    [Required(AllowEmptyStrings = false)]
    public string SiteBaseUrl { get; set; } = "https://virtualeconomyindex.com";

    /// <summary><c>Distribution:Channels:&lt;name&gt;</c>, by the name of the channel.</summary>
    public Dictionary<string, DistributionChannelOptions> Channels { get; set; } = new(StringComparer.Ordinal);

    [Required]
    public DistributionLimitOptions Limits { get; set; } = new();

    /// <summary><c>Distribution:ImageDirectory</c>: where the pictures wait until they are sent, under the content root.</summary>
    [Required(AllowEmptyStrings = false)]
    public string ImageDirectory { get; set; } = "App_Data/distribution";

    public bool IsChannelEnabled(string channelName) =>
        Enabled && Channels.TryGetValue(channelName, out var channel) && channel.Enabled;
}

/// <summary>The keys every channel has; its own keys are bound by its adapter.</summary>
public sealed class DistributionChannelOptions
{
    public bool Enabled { get; set; }

    /// <summary>The longest text of a post, without the link.</summary>
    [Range(50, 1000)]
    public int MaximumTextLength { get; set; } = 250;

    /// <summary>The most posts of a day; null means <c>Distribution:Limits:MaximumPostsPerChannelPerDay</c>.</summary>
    [Range(1, 100)]
    public int? MaximumPostsPerDay { get; set; }
}

/// <summary><c>Distribution:Limits</c>.</summary>
public sealed class DistributionLimitOptions
{
    [Range(1, 100)]
    public int MaximumPostsPerChannelPerDay { get; set; } = 24;

    [Range(5, 1440)]
    public int MinimumMinutesBetweenPosts { get; set; } = 40;

    [Range(1, 10)]
    public int MaximumAttempts { get; set; } = 3;

    /// <summary>A post that could not go out within this time is dropped, because its prices are old.</summary>
    [Range(5, 1440)]
    public int MaximumDelayMinutes { get; set; } = 120;

    /// <summary>Pictures older than this are deleted.</summary>
    [Range(1, 365)]
    public int ImageRetentionDays { get; set; } = 3;

    [Range(1, 300)]
    public int RequestTimeoutSeconds { get; set; } = 20;
}
