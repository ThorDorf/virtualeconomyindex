namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>The index of the hub: its value, its line over the chosen range and the texts beside them.</summary>
/// <param name="Title">The name of the index.</param>
/// <param name="Data">The daily values of the chosen range.</param>
/// <param name="BaseStatement">The sentence that names the base value and its day.</param>
/// <param name="ValueText">The current value as printed, or null when there is none.</param>
/// <param name="ChangePercent">The change over the range of the line.</param>
/// <param name="Path">The page of the index.</param>
public sealed record GameHubIndexStage(
    string Title,
    IndexChartData Data,
    string BaseStatement,
    string? ValueText,
    decimal? ChangePercent,
    string Path);
