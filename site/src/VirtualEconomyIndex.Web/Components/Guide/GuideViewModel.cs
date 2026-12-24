namespace VirtualEconomyIndex.Web.Components.Guide;

/// <param name="Stops">The stops in their order.</param>
/// <param name="IsOffered">Whether this page asks a new visitor if they want the guide.</param>
/// <param name="OfferCount">How many pages may ask.</param>
/// <param name="StyleSheetUrl">The style sheet the script loads when it shows something.</param>
public sealed record GuideViewModel(IReadOnlyList<GuideStop> Stops, bool IsOffered, int OfferCount, string StyleSheetUrl);
