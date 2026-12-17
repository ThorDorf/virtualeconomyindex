namespace VirtualEconomyIndex.Web.Seo.StructuredData.Product;

/// <summary>The facts of one product page (a variant or a case) that the <c>Product</c> node states.</summary>
/// <param name="Name">For a variant, <c>{Item} ({Variant})</c>.</param>
/// <param name="Description">The visible description of the page.</param>
/// <param name="ImagePath">The path of the image; made absolute from the public origin.</param>
/// <param name="Path">The canonical path of the page.</param>
/// <param name="CategoryTrail">For example <c>Counter-Strike 2</c>, <c>Rifles</c>, <c>AK-47</c>.</param>
/// <param name="Properties">For example <c>Rarity</c> to <c>Classified</c>.</param>
/// <param name="LowestPrice">The lowest current ask across marketplaces in United States dollars, or null when there is none.</param>
/// <param name="HighestPrice">The highest of the marketplaces' lowest asks; falls back to <paramref name="LowestPrice"/> when null.</param>
/// <param name="OfferCount">The number of listings across marketplaces.</param>
public sealed record ProductFacts(
    string Name,
    string Description,
    string ImagePath,
    string Path,
    IReadOnlyList<string> CategoryTrail,
    IReadOnlyList<KeyValuePair<string, string>> Properties,
    decimal? LowestPrice,
    decimal? HighestPrice,
    int OfferCount);
