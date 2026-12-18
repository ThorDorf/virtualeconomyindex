namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

/// <summary>The sentences of a page's "Data summary" and whether there are at least as many as the page type requires.</summary>
public sealed record DataSummary(IReadOnlyList<string> Sentences, bool MeetsMinimum);
