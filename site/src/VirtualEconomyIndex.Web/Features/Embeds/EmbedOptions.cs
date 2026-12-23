using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Embeds;

/// <summary>Settings of the charts other sites show in a frame (decision HOST-4; task API-030).</summary>
public sealed class EmbedOptions
{
    public const string SectionName = "Embeds";

    /// <summary>False takes the frames and the texts that offer them off the site.</summary>
    public bool Enabled { get; set; }

    /// <summary>The height of the frame in the snippet, in pixels.</summary>
    [Range(200, 800)]
    public int FrameHeight { get; set; }
}
