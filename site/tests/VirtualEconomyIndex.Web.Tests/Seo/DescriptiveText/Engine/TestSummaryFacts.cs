namespace VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.Engine;

/// <summary>Facts for the engine tests: one optional formatted value per token.</summary>
public sealed record TestSummaryFacts(string? Price = "$12.34", string? Count = "7", bool Applies = true);
