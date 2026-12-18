namespace VirtualEconomyIndex.Web.Seo.StructuredData.Dataset;

/// <summary>The facts of one index or statistics page that the <c>Dataset</c> node states.</summary>
/// <param name="Name">For example <c>VEI CS2 100</c>.</param>
/// <param name="Description">The visible description of the dataset.</param>
/// <param name="Path">The canonical path of the page.</param>
/// <param name="FirstDate">The first day of the series; the coverage is open-ended.</param>
/// <param name="VariableMeasured">For example <c>Index value in United States dollars</c>.</param>
/// <param name="MethodologyPath">The path of the methodology page, or null when there is none.</param>
/// <param name="DownloadUrl">The absolute URL of the CSV download, or null when no download exists yet.</param>
public sealed record DatasetFacts(
    string Name,
    string Description,
    string Path,
    DateOnly FirstDate,
    string VariableMeasured,
    string? MethodologyPath,
    string? DownloadUrl);
