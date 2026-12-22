namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>The index chart of the hub: the series and the texts and links of <c>IndexChart</c>.</summary>
public sealed record GameHubIndexChart(
    string Title,
    IndexChartData Data,
    string BaseStatement,
    string ConstituentsPath,
    string MethodologyPath);
