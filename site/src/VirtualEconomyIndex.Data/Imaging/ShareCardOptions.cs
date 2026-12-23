using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Data.Imaging;

/// <summary>The section <c>ShareCards</c>.</summary>
public sealed class ShareCardOptions
{
    public const string SectionName = "ShareCards";

    /// <summary><c>MaximumConcurrentRenders</c>: how many pictures are drawn at the same time.</summary>
    [Range(1, 16)]
    public int MaximumConcurrentRenders { get; set; } = 2;

    /// <summary><c>MaximumWaitSeconds</c>: how long a further request waits for its turn before it gets a <see cref="TimeoutException"/>.</summary>
    [Range(1, 30)]
    public int MaximumWaitSeconds { get; set; } = 5;
}
