namespace VirtualEconomyIndex.Web.Pages.Statistics.Topic;

/// <summary>The way to one statistics page: its figure of today.</summary>
/// <param name="UrlPath">The page.</param>
/// <param name="Figure">The figure as printed.</param>
/// <param name="Label">What the figure is.</param>
/// <param name="Tint">The colour, hue step 0 to 11.</param>
public sealed record StatisticsCard(string UrlPath, string Figure, string Label, int Tint);
