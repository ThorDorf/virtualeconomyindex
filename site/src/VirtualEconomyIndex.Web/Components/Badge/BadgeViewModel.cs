namespace VirtualEconomyIndex.Web.Components.Badge;

/// <summary>The values the Badge markup is written from; every value is resolved by <see cref="BadgeViewComponent"/>.</summary>
/// <param name="Text">The label text, already localised by the caller.</param>
/// <param name="Variant">The variant; it selects the class modifier.</param>
/// <param name="VariantClass">The lower-case class modifier of <paramref name="Variant"/>, for example <c>gain</c>.</param>
public sealed record BadgeViewModel(string Text, BadgeVariant Variant, string VariantClass);
