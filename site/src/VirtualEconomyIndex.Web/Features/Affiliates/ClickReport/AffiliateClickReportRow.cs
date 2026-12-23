namespace VirtualEconomyIndex.Web.Features.Affiliates.ClickReport;

/// <summary>The clicks of one value of one dimension, for example <c>placement</c>, <c>ComparisonTable</c>.</summary>
public sealed record AffiliateClickReportRow(string Dimension, string Value, int Clicks);
