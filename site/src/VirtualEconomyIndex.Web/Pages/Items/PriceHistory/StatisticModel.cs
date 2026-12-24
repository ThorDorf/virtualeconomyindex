namespace VirtualEconomyIndex.Web.Pages.Items.PriceHistory;

/// <summary>The parameters of one <c>vc:statistic-tile</c>; an empty value prints the missing-value dash.</summary>
public sealed record StatisticModel(string Label, string Value, string? FullValue, string MethodologyPath, string? Note);
