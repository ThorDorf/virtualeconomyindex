namespace VirtualEconomyIndex.Web.Components.VariantSelector;

/// <summary>One variant of a skin: a quality and exterior combination with its lowest price and its page.</summary>
/// <param name="Quality">The quality: Normal, StatTrak or Souvenir.</param>
/// <param name="Exterior">The exterior (wear level).</param>
/// <param name="Price">The price in United States dollars; <c>null</c> when the variant exists but has no price yet.</param>
/// <param name="Url">The path of the variant page; <c>null</c> when it is not served, and the price is then printed without a link.</param>
/// <param name="Available">Whether the variant can currently be bought; an unavailable variant is printed as a dash.</param>
/// <param name="Shown">Whether this is the variant whose price the page shows; it is marked also when it has no page of its own.</param>
/// <param name="Slug">The address part of the variant, such as "field-tested".</param>
public sealed record VariantCell(VariantQuality Quality, VariantExterior Exterior, decimal? Price, string? Url, bool Available, bool Shown = false, string? Slug = null);
