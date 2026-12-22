namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>One statistic tile of the hub; the values are the parameters of <c>StatisticTile</c>.</summary>
public sealed record GameHubTile(
    string Label,
    string Value,
    string? FullValue = null,
    decimal? ChangePercent = null,
    string? MethodologyPath = null,
    string? Note = null);
