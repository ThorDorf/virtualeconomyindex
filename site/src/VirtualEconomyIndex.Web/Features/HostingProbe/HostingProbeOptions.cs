using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.HostingProbe;

/// <summary>
/// The <c>HostingProbe</c> configuration section. The defaults below are the values of task OPS-021; any of them can be
/// changed through configuration (for example the environment variable <c>HostingProbe__RoundTripCount</c>).
/// </summary>
public sealed class HostingProbeOptions
{
    public const string SectionName = "HostingProbe";

    /// <summary>The outbound HTTPS addresses tried when <see cref="OutboundUrls"/> is not configured.</summary>
    public static readonly IReadOnlyList<string> DefaultOutboundUrls = ["https://api.github.com/zen", "https://steamcommunity.com/"];

    /// <summary>The folder whose writability is checked, relative to the content root (architecture section 9.2).</summary>
    [Required(AllowEmptyStrings = false)]
    public string AppDataDirectory { get; set; } = "App_Data";

    /// <summary>How many <c>SELECT 1</c> round trips the median is taken over.</summary>
    [Range(1, 1000)]
    public int RoundTripCount { get; set; } = 20;

    /// <summary>Rows in the one multi-row <c>INSERT ... ON DUPLICATE KEY UPDATE</c> (decision TECH-3: at most 1,000).</summary>
    [Range(1, 1000)]
    public int InsertRowCount { get; set; } = 1000;

    /// <summary>The outbound HTTPS addresses, one line each; empty means <see cref="DefaultOutboundUrls"/>.</summary>
    public IList<string> OutboundUrls { get; } = [];

    /// <summary>How long one outbound request may take.</summary>
    [Range(1, 60)]
    public int OutboundTimeoutSeconds { get; set; } = 10;

    /// <summary>The <c>User-Agent</c> of the outbound requests (api.github.com refuses requests without one).</summary>
    [Required(AllowEmptyStrings = false)]
    public string OutboundUserAgent { get; set; } = "VirtualEconomyIndex-HostingProbe";

    /// <summary>The configured outbound addresses, or the defaults when none are configured.</summary>
    public IReadOnlyList<string> EffectiveOutboundUrls => OutboundUrls.Count == 0 ? DefaultOutboundUrls : [.. OutboundUrls];
}
