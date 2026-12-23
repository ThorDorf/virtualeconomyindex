using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Features.Embeds;

/// <summary>What a frame shows, already formatted.</summary>
/// <param name="Name">The item, case or index.</param>
/// <param name="Detail">The version of the item, or null.</param>
/// <param name="ValueText">The price or index value.</param>
/// <param name="Note">What the value is and when it was observed (decision DATA-3).</param>
/// <param name="Points">The daily closes, oldest first; fewer than two draw no line.</param>
/// <param name="FormatValue">Prints a value of the line as <paramref name="ValueText"/> is printed.</param>
/// <param name="HueStep">The background colour, 0 to 11; null is neutral.</param>
/// <param name="PagePath">The page on this site that shows the same figures.</param>
/// <param name="CacheTags">The cache tags of the figures.</param>
/// <param name="CachePolicyName">The output cache policy of the page.</param>
public sealed record EmbedChart(
    string Name,
    string? Detail,
    string ValueText,
    string Note,
    IReadOnlyList<ChartPoint> Points,
    Func<decimal, string> FormatValue,
    int? HueStep,
    string PagePath,
    IReadOnlyList<string> CacheTags,
    string CachePolicyName);
