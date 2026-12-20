using Microsoft.AspNetCore.Html;

namespace VirtualEconomyIndex.Web.Components.Callout;

/// <summary>The values the callout markup is written from; every value is resolved by <see cref="CalloutViewComponent"/>.</summary>
/// <param name="Variant">The variant.</param>
/// <param name="VariantClass">The lower-case class modifier of <paramref name="Variant"/>, for example <c>warning</c>.</param>
/// <param name="IconName">The sprite symbol drawn beside the title.</param>
/// <param name="Title">The title as printed: the caller's title, or the variant word; <c>null</c> prints no title element.</param>
/// <param name="Body">The content of the callout, already rendered by the caller.</param>
public sealed record CalloutViewModel(
    CalloutVariant Variant,
    string VariantClass,
    string IconName,
    string? Title,
    IHtmlContent Body);
