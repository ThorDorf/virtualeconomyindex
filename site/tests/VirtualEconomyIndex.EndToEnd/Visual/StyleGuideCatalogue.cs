namespace VirtualEconomyIndex.EndToEnd.Visual;

/// <summary>Everything the style guide offers: the pages that answered 200 (the index first) and every case on them.</summary>
public sealed record StyleGuideCatalogue(IReadOnlyList<StyleGuidePage> Pages, IReadOnlyList<StyleGuideCase> Cases);
